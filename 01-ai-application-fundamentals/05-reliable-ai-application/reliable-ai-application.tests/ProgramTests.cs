using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

public class ProgramTests
{
    // The full application uses the calculator once, then sends a clean schema request to the same provider.
    [Theory]
    [InlineData("OpenRouter")]
    [InlineData("Gemini")]
    public async Task Native_runs_accept_the_expected_profile_and_keep_the_requests_separate(string providerString)
    {
        // Arrange
        using var resumeResponseHandler = new ResumeResponseHandler(
            ResumeTestData.ToolReply(),
            ResumeTestData.TextReply(ResumeTestData.ReadProfileJson()));
        using var httpClient = new HttpClient(resumeResponseHandler);

        // Act
        CandidateProfile? candidateProfile = await Program.RunAsync(
            AppContext.BaseDirectory,
            CreateTestSettings(providerString),
            httpClient);

        // Assert
        Assert.NotNull(candidateProfile);
        Assert.Equal(
            "Nora Vale",
            candidateProfile.NameString);
        Assert.Null(candidateProfile.PhoneString);
        Assert.Equal(
            36,
            candidateProfile.ExperienceMonthsInt);
        Assert.Equal(
            "meets_minimum",
            candidateProfile.RequirementStatusString);
        Assert.Equal(
            2,
            resumeResponseHandler.RequestBodyStrings.Count);
        using JsonDocument calculationJsonDocument = JsonDocument.Parse(resumeResponseHandler.RequestBodyStrings[0]);
        using JsonDocument profileJsonDocument = JsonDocument.Parse(resumeResponseHandler.RequestBodyStrings[1]);
        AssertCalculationRequest(calculationJsonDocument.RootElement);
        AssertProfileRequest(profileJsonDocument.RootElement);
    }

    // Input validation and selection have outcomes before settings or HTTP are needed.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Invalid_input_and_no_matching_role_make_zero_requests(bool invalidBool)
    {
        // Arrange
        Resume resume = ResumeTestData.ReadResume();
        Requirement requirement = ResumeTestData.ReadRequirement() with
        {
            SkillString = "Rust",
            MinimumMonthsInt = invalidBool ? 0 : 30
        };
        using var resumeInputFolder = new ResumeInputFolder(
            resume,
            requirement);
        using var resumeResponseHandler = new ResumeResponseHandler();
        using var httpClient = new HttpClient(resumeResponseHandler);

        // Act
        // Assert
        if (invalidBool)
        {
            InvalidDataException invalidDataException = await Assert.ThrowsAsync<InvalidDataException>(() =>
                Program.RunAsync(
                    resumeInputFolder.PathString,
                    httpClient: httpClient));
            Assert.Contains(
                "/minimumMonths",
                invalidDataException.Message);
        }
        else
        {
            Assert.Null(await Program.RunAsync(
                resumeInputFolder.PathString,
                httpClient: httpClient));
        }

        Assert.Empty(resumeResponseHandler.RequestBodyStrings);
    }

    // Missing, repeated, unknown, and altered tool calls must stop before the second model request.
    [Theory]
    [InlineData(
        "missing",
        "successful CalculateExperience")]
    [InlineData(
        "repeated",
        "exactly one function call")]
    [InlineData(
        "unknown",
        "successful CalculateExperience")]
    [InlineData(
        "changed IDs",
        "all selected role IDs")]
    [InlineData(
        "extra argument",
        "only the roleIdStrings")]
    public async Task Rejected_tool_requests_stop_before_drafting(
        string scenarioString,
        string expectedMessageString)
    {
        // Arrange
        string replyString = scenarioString switch
        {
            "missing" => ResumeTestData.TextReply("36 full calendar months."),
            "repeated" => ResumeTestData.ToolReply(callCountInt: 2),
            "unknown" => ResumeTestData.ToolReply(toolNameString: "OtherTool"),
            "changed IDs" => ResumeTestData.ToolReply("""{"roleIdStrings":["R1","R2","R4"]}"""),
            "extra argument" => ResumeTestData.ToolReply("""{"roleIdStrings":["R1","R2","R3"],"months":42}"""),
            _ => throw new ArgumentOutOfRangeException(nameof(scenarioString))
        };
        using var resumeResponseHandler = new ResumeResponseHandler(replyString);
        using var httpClient = new HttpClient(resumeResponseHandler);

        // Act
        InvalidDataException invalidDataException = await Assert.ThrowsAsync<InvalidDataException>(() =>
            Program.RunAsync(
                AppContext.BaseDirectory,
                CreateTestSettings(),
                httpClient));

        // Assert
        Assert.Contains(
            expectedMessageString,
            invalidDataException.Message);
        Assert.Single(resumeResponseHandler.RequestBodyStrings);
    }

    // A valid object with the wrong total and an incomplete answer both fail without extra requests.
    [Theory]
    [InlineData(
        "42 months",
        "experienceMonths")]
    [InlineData(
        "empty",
        "nonempty final profile")]
    [InlineData(
        "truncated",
        "truncated the profile")]
    [InlineData(
        "function call",
        "without function calls")]
    public async Task Invalid_final_answers_are_rejected_after_two_calls(
        string scenarioString,
        string expectedMessageString)
    {
        // Arrange
        CandidateProfile candidateProfile = ResumeTestData.ReadProfile() with
        {
            ExperienceMonthsInt = 42
        };
        string replyString = scenarioString switch
        {
            "42 months" => ResumeTestData.TextReply(JsonSerializer.Serialize(candidateProfile)),
            "empty" => ResumeTestData.TextReply(""),
            "truncated" => ResumeTestData.TextReply(
                ResumeTestData.ReadProfileJson(),
                "length"),
            "function call" => ResumeTestData.ToolReply(),
            _ => throw new ArgumentOutOfRangeException(nameof(scenarioString))
        };
        using var resumeResponseHandler = new ResumeResponseHandler(
            ResumeTestData.ToolReply(),
            replyString);
        using var httpClient = new HttpClient(resumeResponseHandler);

        // Act
        InvalidDataException invalidDataException = await Assert.ThrowsAsync<InvalidDataException>(() =>
            Program.RunAsync(
                AppContext.BaseDirectory,
                CreateTestSettings(),
                httpClient));

        // Assert
        Assert.Contains(
            expectedMessageString,
            invalidDataException.Message);
        Assert.Equal(
            2,
            resumeResponseHandler.RequestBodyStrings.Count);
    }

    // An incomplete date stays null in the source-backed profile and changes the checked outcome.
    [Fact]
    public async Task Missing_source_date_produces_an_accepted_insufficient_evidence_profile()
    {
        // Arrange
        Resume resume = ResumeTestData.ReadResume();
        resume.ResumeRoles[1] = resume.ResumeRoles[1] with
        {
            EndDateOnly = null
        };
        CandidateProfile exampleCandidateProfile = ResumeTestData.ReadProfile() with
        {
            ExperienceMonthsInt = null,
            RequirementStatusString = "insufficient_evidence"
        };
        exampleCandidateProfile.ProfileRoles[1] = exampleCandidateProfile.ProfileRoles[1] with
        {
            EndDateOnly = null
        };
        using var resumeInputFolder = new ResumeInputFolder(
            resume,
            ResumeTestData.ReadRequirement());
        using var resumeResponseHandler = new ResumeResponseHandler(
            ResumeTestData.ToolReply(),
            ResumeTestData.TextReply(JsonSerializer.Serialize(exampleCandidateProfile)));
        using var httpClient = new HttpClient(resumeResponseHandler);

        // Act
        CandidateProfile? candidateProfile = await Program.RunAsync(
            resumeInputFolder.PathString,
            CreateTestSettings(),
            httpClient);

        // Assert
        Assert.NotNull(candidateProfile);
        Assert.Null(candidateProfile.ExperienceMonthsInt);
        Assert.Null(candidateProfile.ProfileRoles[1].EndDateOnly);
        Assert.Equal(
            "insufficient_evidence",
            candidateProfile.RequirementStatusString);
        Assert.Equal(
            2,
            resumeResponseHandler.RequestBodyStrings.Count);
        using JsonDocument profileJsonDocument = JsonDocument.Parse(resumeResponseHandler.RequestBodyStrings[1]);
        using JsonDocument inputJsonDocument = ReadUserInput(profileJsonDocument.RootElement);
        Assert.Equal(
            JsonValueKind.Null,
            inputJsonDocument.RootElement.GetProperty("calculation").GetProperty("experienceMonths").ValueKind);
    }

    // Cancellation must still reach the transport during the second run of the same workflow.
    [Fact]
    public async Task Caller_cancellation_stops_the_second_native_request()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();
        using var resumeResponseHandler = new ResumeResponseHandler(
            ResumeTestData.ToolReply(),
            ResumeTestData.TextReply(ResumeTestData.ReadProfileJson()))
        {
            BeforeResponseAction = requestCountInt =>
            {
                if (requestCountInt == 2)
                {
                    cancellationTokenSource.Cancel();
                }
            }
        };
        using var httpClient = new HttpClient(resumeResponseHandler);

        // Act
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Program.RunAsync(
            AppContext.BaseDirectory,
            CreateTestSettings(),
            httpClient,
            cancellationTokenSource.Token));

        // Assert
        Assert.Equal(
            2,
            resumeResponseHandler.RequestBodyStrings.Count);
    }

    // The first request receives only IDs and the real native function declaration.
    private static void AssertCalculationRequest(JsonElement requestJsonElement)
    {
        Assert.False(requestJsonElement.TryGetProperty(
            "response_format",
            out _));
        JsonElement toolJsonElement = Assert.Single(requestJsonElement.GetProperty("tools").EnumerateArray())
            .GetProperty("function");
        Assert.Equal(
            "CalculateExperience",
            toolJsonElement.GetProperty("name").GetString());
        Assert.Equal(
            "roleIdStrings",
            Assert.Single(toolJsonElement.GetProperty("parameters").GetProperty("properties").EnumerateObject()).Name);
        using JsonDocument inputJsonDocument = ReadUserInput(requestJsonElement);
        JsonElement roleIdsJsonElement = inputJsonDocument.RootElement.GetProperty("roleIds");
        Assert.Equal(
            ["R1", "R2", "R3"],
            roleIdsJsonElement.EnumerateArray().Select(idJsonElement => idJsonElement.GetString()));
        Assert.Single(inputJsonDocument.RootElement.EnumerateObject());
    }

    // The second run carries the authored schema, selected source facts, and checked value from C#.
    private static void AssertProfileRequest(JsonElement requestJsonElement)
    {
        Assert.False(requestJsonElement.TryGetProperty(
            "tools",
            out _));
        JsonElement schemaJsonElement = requestJsonElement.GetProperty("response_format").GetProperty("json_schema");
        Assert.True(schemaJsonElement.GetProperty("strict").GetBoolean());
        JsonNode authoredSchemaJsonNode = JsonNode.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory,
            "profile.schema.json")))!;
        JsonNode sentSchemaJsonNode = JsonNode.Parse(schemaJsonElement.GetProperty("schema").GetRawText())!;

        // The SDK may express the lower bound as a description. The local schema enforces it.
        authoredSchemaJsonNode["properties"]!["experienceMonths"]!.AsObject().Remove("minimum");
        JsonObject sentMonthsJsonObject = sentSchemaJsonNode["properties"]!["experienceMonths"]!.AsObject();
        sentMonthsJsonObject.Remove("minimum");
        sentMonthsJsonObject.Remove("description");
        Assert.True(
            JsonNode.DeepEquals(
                authoredSchemaJsonNode,
                sentSchemaJsonNode),
            $"Sent schema: {schemaJsonElement.GetProperty("schema").GetRawText()}");

        using JsonDocument inputJsonDocument = ReadUserInput(requestJsonElement);
        JsonElement contextJsonElement = inputJsonDocument.RootElement.GetProperty("context");
        Assert.Equal(
            "C#",
            contextJsonElement.GetProperty("requirement").GetProperty("skill").GetString());
        Assert.Equal(
            ["R1", "R2", "R3"],
            contextJsonElement.GetProperty("roles").EnumerateArray().Select(roleJsonElement =>
                roleJsonElement.GetProperty("id").GetString()));
        Assert.DoesNotContain(
            "Alder Archive",
            contextJsonElement.GetRawText());
        JsonElement calculationJsonElement = inputJsonDocument.RootElement.GetProperty("calculation");
        Assert.Equal(
            36,
            calculationJsonElement.GetProperty("experienceMonths").GetInt32());
        Assert.Equal(
            "meets_minimum",
            calculationJsonElement.GetProperty("requirementStatus").GetString());
    }

    // Every run has one system instruction and one user message, with no earlier assistant text.
    private static JsonDocument ReadUserInput(JsonElement requestJsonElement)
    {
        JsonElement messagesJsonElement = requestJsonElement.GetProperty("messages");
        Assert.Equal(
            ["system", "user"],
            messagesJsonElement.EnumerateArray().Select(messageJsonElement =>
                messageJsonElement.GetProperty("role").GetString()));
        return JsonDocument.Parse(messagesJsonElement[1].GetProperty("content").GetString()!);
    }

    // Fake provider settings let the tests run without credentials or network access.
    private static ProviderSettings CreateTestSettings(string providerString = "OpenRouter")
    {
        return new(
            providerString,
            "test-key",
            "test-model",
            new Uri("https://example.invalid/v1"));
    }
}
