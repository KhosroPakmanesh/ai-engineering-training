using System.Text.Json;
using System.Text.Json.Serialization;
using Json.Schema;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

public static class Program
{
    // Keep console exit codes and error messages at the entry point.
    public static async Task<int> Main()
    {
        try
        {
            await RunAsync(AppContext.BaseDirectory);
            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine(
                $"STATUS | Canceled or exceeded the {AiClientFactory.RequestTimeoutSeconds}-second deadline.");
            return 1;
        }
        catch (Exception errorException)
        {
            Console.Error.WriteLine($"STATUS | Rejected{Environment.NewLine}{errorException.Message}");
            return 1;
        }
    }

    // Tests follow the same stages with the same agent and a local HTTP transport.
    internal static async Task<CandidateProfile?> RunAsync(
        string folderString,
        ProviderSettings? providerSettings = null,
        HttpClient? httpClient = null,
        CancellationToken cancellationToken = default)
    {
        //------------------------------------------------------------------------//
        //                              PREPARATION                               //
        //------------------------------------------------------------------------//

        // 1. Load and validate the original inputs before preparing any requests.
        JsonSerializerOptions sourceJsonSerializerOptions = new()
        {
            AllowDuplicateProperties = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectNullableAnnotations = true
        };
        string resumeString = await File.ReadAllTextAsync(
            Path.Combine(
                folderString,
                "SampleData",
                "resume.json"),
            cancellationToken);
        Resume resume = JsonSerializer.Deserialize<Resume>(
            resumeString,
            sourceJsonSerializerOptions) ?? throw new InvalidDataException("resume.json must contain a résumé.");
        string requirementString = await File.ReadAllTextAsync(
            Path.Combine(
                folderString,
                "SampleData",
                "requirement.json"),
            cancellationToken);
        Requirement requirement = JsonSerializer.Deserialize<Requirement>(
            requirementString,
            sourceJsonSerializerOptions) ?? throw new InvalidDataException(
                "requirement.json must contain a requirement.");
        ResumeInputsValidator.Validate(
            resume,
            requirement);

        // 2. Choose the role facts the model may see. With no matches, we can answer locally.
        List<ResumeRole> selectedResumeRoles = ContextSelector.SelectRoles(
            resume.ResumeRoles,
            requirement);
        List<ResumeRole> excludedResumeRoles = resume.ResumeRoles.Except(selectedResumeRoles).ToList();
        OutputPrinter.PrintIntroduction(
            requirement,
            selectedResumeRoles,
            excludedResumeRoles);
        if (selectedResumeRoles.Count == 0)
        {
            OutputPrinter.PrintInsufficientContext();
            OutputPrinter.PrintTakeaway();
            return null;
        }

        // 3. Read one schema for both the request and its local check, and size-check the selected context.
        string schemaString = await File.ReadAllTextAsync(
            Path.Combine(
                folderString,
                "profile.schema.json"),
            cancellationToken);
        JsonElement schemaJsonElement = JsonElement.Parse(
            schemaString,
            new JsonDocumentOptions
            {
                AllowDuplicateProperties = false
            });
        JsonSchema profileJsonSchema = JsonSchema.FromText(schemaString);
        JsonElement profileContextJsonElement = ResumeAssistant.PrepareProfileContext(
            resume,
            selectedResumeRoles,
            requirement);
        providerSettings ??= await SettingsReader.ReadSettingsAsync(
            folderString,
            cancellationToken);
        OutputPrinter.PrintRequestPlan(providerSettings);

        //------------------------------------------------------------------------//
        //                         CALCULATION AND PROFILE                        //
        //------------------------------------------------------------------------//

        // 1. One deadline covers both runs and the tool and retry waits between them.
        cancellationToken.ThrowIfCancellationRequested();
        using var deadlineCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadlineCancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(AiClientFactory.RequestTimeoutSeconds));
        using var functionInvokingChatClient = new FunctionInvokingChatClient(new AiClientFactory().CreateClient(
            providerSettings,
            httpClient))
        {
            MaximumIterationsPerRequest = 1,
            MaximumConsecutiveErrorsPerRequest = 0,
            AllowConcurrentInvocation = false,
            TerminateOnUnknownCalls = true,
            FunctionInvoker = ResumeAssistant.InvokeCalculationAsync
        };
        ChatClientAgent chatClientAgent = new(
            functionInvokingChatClient,
            new ChatClientAgentOptions
            {
                Name = "ResumeAssistant",
                UseProvidedChatClientAsIs = true
            });

        // 2. Require an actual calculator result before spending a second model call.
        AgentResponse calculationAgentResponse = await ResumeAssistant.RequestCalculationAsync(
            chatClientAgent,
            selectedResumeRoles,
            requirement,
            deadlineCancellationTokenSource.Token);
        ExperienceResult experienceResult = ResumeAssistant.ReadCalculation(calculationAgentResponse);
        string requirementStatusString = ExperienceCalculator.GetRequirementStatus(
            experienceResult,
            requirement);

        // 3. Start a fresh run of the same agent with the source facts and the checked calculation.
        AgentResponse profileAgentResponse = await ResumeAssistant.RequestProfileAsync(
            chatClientAgent,
            profileContextJsonElement,
            experienceResult.TotalMonthsInt,
            requirementStatusString,
            schemaJsonElement,
            deadlineCancellationTokenSource.Token);

        //------------------------------------------------------------------------//
        //                            ACCEPTANCE CHECKS                           //
        //------------------------------------------------------------------------//

        // 1. Check the original JSON before conversion can discard or change any fields.
        string profileString = profileAgentResponse.Messages.Single(chatMessage =>
            chatMessage.Role == ChatRole.Assistant).Text;
        ProfileSchemaValidator.Validate(
            profileString,
            profileJsonSchema);
        CandidateProfile candidateProfile = JsonSerializer.Deserialize<CandidateProfile>(
            profileString,
            JsonSerializerOptions.Web) ?? throw new InvalidDataException("The response did not contain a profile.");

        // 2. Check both the source facts and the result from the actual calculator run.
        ProfileValidator.Validate(
            candidateProfile,
            resume,
            selectedResumeRoles,
            experienceResult,
            requirementStatusString);

        //------------------------------------------------------------------------//
        //                          RESULTS AND TAKEAWAY                          //
        //------------------------------------------------------------------------//

        // 1. Show an accepted profile only after all of its checks have passed.
        OutputPrinter.PrintResults(
            candidateProfile,
            experienceResult,
            calculationAgentResponse.Usage,
            profileAgentResponse.Usage);
        OutputPrinter.PrintTakeaway();
        return candidateProfile;
    }
}
