using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LlmBenchmarking;
using Microsoft.Extensions.AI;

const int caseCountInt = 5;

try
{
    //------------------------------------------------------------------------//
    //                              PREPARATION                               //
    //------------------------------------------------------------------------//

    // 1. Check the full dataset and freeze the prompts before either model runs.
    string folderString = AppContext.BaseDirectory;
    string datasetJsonString = await File.ReadAllTextAsync(Path.Combine(
        folderString,
        "SampleData",
        "GoldenCases.json"));

    List<BenchmarkCase> benchmarkCases = JsonSerializer.Deserialize<List<BenchmarkCase>>(datasetJsonString)
        ?? throw new InvalidDataException("GoldenCases.json must contain a list of cases.");
    DatasetValidator.Validate(benchmarkCases);
    ArgumentOutOfRangeException.ThrowIfLessThan(caseCountInt, 1);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(caseCountInt, benchmarkCases.Count);

    List<PreparedCase> preparedCases = PromptPreparer.Prepare(benchmarkCases.Take(caseCountInt));
    string promptsSha256String = PromptPreparer.HashPrompts(preparedCases);
    string datasetSha256String = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(datasetJsonString)));

    // 2. Resolve the models together so a missing candidate cannot waste baseline requests.
    (ProviderSettings baselineProviderSettings, ProviderSettings candidateProviderSettings) =
        await SettingsReader.ReadComparisonSettingsAsync(folderString);

    // 3. The learner sees the budget and destination before sending the fictional resumes.
    OutputPrinter.PrintIntroduction(
        baselineProviderSettings,
        candidateProviderSettings,
        caseCountInt);
    OutputPrinter.PrintConfirmation();
    if (Console.ReadLine() != "RUN")
    {
        OutputPrinter.PrintDeclined();
        return 0;
    }

    //------------------------------------------------------------------------//
    //                              COMPARISON                                //
    //------------------------------------------------------------------------//

    // 1. Reuse the same prompt list and keep one native client per model.
    DateTimeOffset runDateTimeOffset = DateTimeOffset.UtcNow;
    var aiClientFactory = new AiClientFactory();
    List<ProviderSettings> providerSettingsList = [baselineProviderSettings, candidateProviderSettings];
    var modelResults = new List<ModelResult>();
    foreach (ProviderSettings providerSettings in providerSettingsList)
    {
        OutputPrinter.PrintModelProgress(providerSettings);
        using IChatClient iChatClient = aiClientFactory.CreateClient(providerSettings);
        List<CaseResult> rawCaseResults = await BenchmarkRequest.CollectAsync(
            iChatClient,
            preparedCases);

        // 2. Score stored answers locally, then calculate measurements with explicit denominators.
        List<CaseResult> scoredCaseResults = await BenchmarkScorer.ScoreAsync(
            preparedCases,
            rawCaseResults);
        ModelSummary modelSummary = MetricsCalculator.Calculate(scoredCaseResults);
        modelResults.Add(new ModelResult(
            providerSettings.ModelString,
            modelSummary,
            scoredCaseResults));
    }

    //------------------------------------------------------------------------//
    //                          RESULTS AND TAKEAWAY                          //
    //------------------------------------------------------------------------//

    // 1. Save results beside the executable so a later run can be compared with this one.
    var benchmarkReport = new BenchmarkReport(
        RunDateTimeOffset: runDateTimeOffset,
        ProviderString: baselineProviderSettings.NameString,
        PromptsSha256String: promptsSha256String,
        DatasetSha256String: datasetSha256String,
        TemperatureFloat: BenchmarkRequest.TemperatureFloat,
        MaxOutputTokensInt: BenchmarkRequest.MaxOutputTokensInt,
        HttpRetryLimitInt: AiClientFactory.MaxRetries,
        CostString: "N/A",
        ModelResults: modelResults);
    string reportPathString = Path.Combine(
        folderString,
        $"benchmark-results-{runDateTimeOffset:yyyyMMdd-HHmmss-fffffff}.json");
    var reportJsonSerializerOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
    await File.WriteAllTextAsync(
        reportPathString,
        JsonSerializer.Serialize(benchmarkReport, reportJsonSerializerOptions));

    // 2. Review failures by case before deciding whether the candidate is ready.
    OutputPrinter.PrintResults(
        benchmarkReport,
        reportPathString);
    OutputPrinter.PrintTakeaway();

    return modelResults.Any(modelResult => modelResult.ModelSummary.ErrorRateDouble > 0) ? 1 : 0;
}
catch (Exception errorException)
{
    Console.Error.WriteLine(errorException.Message);
    return 1;
}
