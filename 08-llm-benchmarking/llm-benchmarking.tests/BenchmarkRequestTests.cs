using System.Net;
using System.Text.Json.Nodes;
using LlmBenchmarking;
using Microsoft.Extensions.AI;
using Xunit;

public sealed class BenchmarkRequestTests
{
    // Both clients must send identical instructions, questions and settings without shared history.
    [Fact]
    public async Task Requests_change_only_the_model()
    {
        // Arrange
        var benchmarkCase = new BenchmarkCase(
            "database",
            "The service uses PostgreSQL.",
            "Which database does the service use?",
            ["PostgreSQL"],
            ["MySQL"],
            true,
            "PostgreSQL");
        BenchmarkCase secondBenchmarkCase = benchmarkCase with
        {
            IdString = "database-followup",
            QuestionString = "What is the service database called?"
        };
        List<BenchmarkCase> benchmarkCases = [benchmarkCase, secondBenchmarkCase];
        DatasetValidator.Validate(benchmarkCases);
        List<PreparedCase> preparedCases = PromptPreparer.Prepare(benchmarkCases);
        var baselineProviderSettings = new ProviderSettings(
            "OpenRouter",
            "test-key",
            "test/current",
            new Uri("https://openrouter.ai/api/v1"));
        var aiClientFactory = new AiClientFactory();
        using var benchmarkHttpMessageHandler = new BenchmarkHttpMessageHandler();
        using var httpClient = new HttpClient(benchmarkHttpMessageHandler);
        using IChatClient baselineIChatClient = aiClientFactory.CreateClient(baselineProviderSettings, httpClient);
        using IChatClient candidateIChatClient = aiClientFactory.CreateClient(
            baselineProviderSettings with { ModelString = "test/candidate" },
            httpClient);

        // Act
        List<CaseResult> baselineCaseResults = await BenchmarkRequest.CollectAsync(baselineIChatClient, preparedCases);
        List<CaseResult> candidateCaseResults = await BenchmarkRequest.CollectAsync(candidateIChatClient, preparedCases);

        // Assert
        Assert.All(baselineCaseResults, caseResult => Assert.Null(caseResult.ErrorString));
        Assert.All(candidateCaseResults, caseResult => Assert.Null(caseResult.ErrorString));
        Assert.Equal(4, benchmarkHttpMessageHandler.RequestBodyStrings.Count);
        for (int indexInt = 0; indexInt < preparedCases.Count; indexInt++)
        {
            JsonObject baselineJsonObject =
                JsonNode.Parse(benchmarkHttpMessageHandler.RequestBodyStrings[indexInt])!.AsObject();
            JsonObject candidateJsonObject =
                JsonNode.Parse(benchmarkHttpMessageHandler.RequestBodyStrings[indexInt + preparedCases.Count])!.AsObject();
            Assert.Equal("test/current", baselineJsonObject["model"]!.GetValue<string>());
            Assert.Equal("test/candidate", candidateJsonObject["model"]!.GetValue<string>());
            JsonArray baselineMessagesJsonArray = baselineJsonObject["messages"]!.AsArray();
            JsonArray candidateMessagesJsonArray = candidateJsonObject["messages"]!.AsArray();
            Assert.Equal(2, baselineMessagesJsonArray.Count);
            Assert.Equal(2, candidateMessagesJsonArray.Count);
            Assert.Contains(preparedCases[indexInt].BenchmarkCase.QuestionString, baselineMessagesJsonArray.ToJsonString());
            Assert.Contains("Do not include Markdown code fences", baselineMessagesJsonArray.ToJsonString());
            Assert.Contains(preparedCases[indexInt].BenchmarkCase.QuestionString, candidateMessagesJsonArray.ToJsonString());
            baselineJsonObject.Remove("model");
            candidateJsonObject.Remove("model");
            Assert.True(JsonNode.DeepEquals(baselineJsonObject, candidateJsonObject));
        }
    }

    // The native provider error becomes an unscored attempt.
    [Fact]
    public async Task Failed_request_cannot_earn_fact_credit()
    {
        // Arrange
        var benchmarkCase = new BenchmarkCase(
            "database",
            "The service uses PostgreSQL.",
            "Which database does the service use?",
            ["PostgreSQL"],
            ["MySQL"],
            true,
            "PostgreSQL");
        List<BenchmarkCase> benchmarkCases = [benchmarkCase];
        DatasetValidator.Validate(benchmarkCases);
        List<PreparedCase> preparedCases = PromptPreparer.Prepare(benchmarkCases);
        using var benchmarkHttpMessageHandler = new BenchmarkHttpMessageHandler(HttpStatusCode.BadRequest);
        using var httpClient = new HttpClient(benchmarkHttpMessageHandler);
        using IChatClient iChatClient = new AiClientFactory().CreateClient(
            new ProviderSettings(
                "OpenRouter",
                "test-key",
                "test/model",
                new Uri("https://openrouter.ai/api/v1")),
            httpClient);

        // Act
        List<CaseResult> caseResults = await BenchmarkRequest.CollectAsync(iChatClient, preparedCases);
        List<CaseResult> scoredCaseResults = await BenchmarkScorer.ScoreAsync(preparedCases, caseResults);
        ModelSummary modelSummary = MetricsCalculator.Calculate(scoredCaseResults);

        // Assert
        Assert.Single(benchmarkHttpMessageHandler.RequestBodyStrings);
        CaseResult caseResult = Assert.Single(scoredCaseResults);
        Assert.NotNull(caseResult.ErrorString);
        Assert.Null(caseResult.CaseScore);
        Assert.Equal(1.0, modelSummary.ErrorRateDouble);
        Assert.Equal(0.0, modelSummary.FactRecallDouble);
    }
}
