using System.Net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Xunit;

namespace HybridLlmEvaluation;

public sealed class RequestBudgetTests
{
    // The SDK retry and the next rubric wait for the same model, and an exhausted stage stays closed.
    [Fact]
    public async Task Counts_retries_and_blocks_calls_past_the_stage_limit()
    {
        // Arrange
        using var testCancellationTokenSource = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var manualTimeProvider = new ManualTimeProvider();
        var requestPacer = new RequestPacer(
            new Dictionary<string, TimeSpan>
            {
                ["test/judge"] = TimeSpan.FromSeconds(13)
            },
            manualTimeProvider);
        var hybridHttpMessageHandler = new HybridHttpMessageHandler((
            indexInt,
            bodyString) =>
            indexInt == 0
                ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : HybridHttpMessageHandler.Reply("<S1>Fixture.</S1><S2>5</S2>"));
        var requestBudget = new RequestBudget(
            1,
            0,
            0,
            innerHttpMessageHandler: hybridHttpMessageHandler,
            requestPacer: requestPacer);
        using var httpClient = new HttpClient(requestBudget);
        using IChatClient iChatClient = new AiClientFactory().CreateClient(
                new ProviderSettings(
                    "OpenRouter",
                    "test-key",
                    "test/judge",
                    new Uri("https://openrouter.ai/api/v1")),
                httpClient)
            .AsBuilder()
            .Use(
                requestBudget.ObserveAsync,
                null)
            .Build();
        var chatConfiguration = new ChatConfiguration(iChatClient);

        // Act
        Task<(JudgeRating GroundednessJudgeRating, JudgeRating RelevanceJudgeRating)> judgeRatingsTask = JudgeRequest.JudgeAsync(
            "Tari wrote a runbook.",
            "What did Tari write?",
            "Tari wrote a runbook.",
            chatConfiguration,
            "test/judge",
            requestBudget,
            RequestStage.Calibration,
            testCancellationTokenSource.Token);
        (TimeSpan retryDelayTimeSpan, Action advanceRetryAction) =
            await manualTimeProvider.ReadDelayAsync(testCancellationTokenSource.Token);
        int attemptsBeforeRetryInt = hybridHttpMessageHandler.RequestBodyStrings.Count;
        advanceRetryAction();

        (TimeSpan relevanceDelayTimeSpan, Action advanceRelevanceAction) =
            await manualTimeProvider.ReadDelayAsync(testCancellationTokenSource.Token);
        int attemptsBeforeRelevanceInt = hybridHttpMessageHandler.RequestBodyStrings.Count;
        advanceRelevanceAction();

        (JudgeRating groundednessJudgeRating, JudgeRating relevanceJudgeRating) = await judgeRatingsTask;
        (JudgeRating skippedGroundednessJudgeRating, JudgeRating skippedRelevanceJudgeRating) = await JudgeRequest.JudgeAsync(
            "Tari wrote a runbook.",
            "What did Tari write?",
            "Tari wrote a runbook.",
            chatConfiguration,
            "test/judge",
            requestBudget,
            RequestStage.Calibration,
            CancellationToken.None);

        // Assert
        Assert.Equal(
            TimeSpan.FromSeconds(13),
            retryDelayTimeSpan);
        Assert.Equal(
            TimeSpan.FromSeconds(13),
            relevanceDelayTimeSpan);
        Assert.Equal(
            1,
            attemptsBeforeRetryInt);
        Assert.Equal(
            2,
            attemptsBeforeRelevanceInt);
        Assert.Equal(
            RatingStatus.Valid,
            groundednessJudgeRating.RatingStatus);
        Assert.Equal(
            RatingStatus.Valid,
            relevanceJudgeRating.RatingStatus);
        Assert.Equal(
            RatingStatus.Skipped,
            skippedGroundednessJudgeRating.RatingStatus);
        Assert.Equal(
            RatingStatus.Skipped,
            skippedRelevanceJudgeRating.RatingStatus);
        Assert.Equal(
            2,
            groundednessJudgeRating.RequestResult!.HttpAttemptCountInt);
        Assert.Equal(
            3,
            hybridHttpMessageHandler.RequestBodyStrings.Count);
        RequestTotals calibrationRequestTotals = requestBudget.GetTotals()
            .Single(requestTotals => requestTotals.RequestStage == RequestStage.Calibration);
        Assert.Equal(
            2,
            calibrationRequestTotals.ModelCallCountInt);
        Assert.Equal(
            3,
            calibrationRequestTotals.HttpAttemptCountInt);
    }

    // A canceled wait across stages must stop before it spends an HTTP attempt.
    [Fact]
    public async Task Canceling_the_pacing_wait_sends_no_request()
    {
        // Arrange
        using var testCancellationTokenSource = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var deadlineCancellationTokenSource = new CancellationTokenSource();
        var manualTimeProvider = new ManualTimeProvider();
        var requestPacer = new RequestPacer(
            new Dictionary<string, TimeSpan>
            {
                ["test/judge"] = TimeSpan.FromSeconds(13)
            },
            manualTimeProvider);
        var hybridHttpMessageHandler = new HybridHttpMessageHandler((
            indexInt,
            bodyString) => HybridHttpMessageHandler.Reply("First reply."));
        var requestBudget = new RequestBudget(
            1,
            1,
            1,
            innerHttpMessageHandler: hybridHttpMessageHandler,
            requestPacer: requestPacer);
        using var httpClient = new HttpClient(requestBudget);
        using IChatClient iChatClient = new AiClientFactory().CreateClient(
                new ProviderSettings(
                    "OpenRouter",
                    "test-key",
                    "test/judge",
                    new Uri("https://openrouter.ai/api/v1")),
                httpClient)
            .AsBuilder()
            .Use(
                requestBudget.ObserveAsync,
                null)
            .Build();
        requestBudget.TryBegin(
            RequestStage.Calibration,
            "test/judge");
        await iChatClient.GetResponseAsync(
            "First request.",
            cancellationToken: testCancellationTokenSource.Token);
        requestBudget.Complete(RequestStatus.Completed);

        // Act
        requestBudget.TryBegin(
            RequestStage.BenchmarkJudging,
            "test/judge");
        Task<ChatResponse> chatResponseTask = iChatClient.GetResponseAsync(
            "Second request.",
            cancellationToken: deadlineCancellationTokenSource.Token);
        (TimeSpan delayTimeSpan, _) = await manualTimeProvider.ReadDelayAsync(testCancellationTokenSource.Token);
        await deadlineCancellationTokenSource.CancelAsync();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => chatResponseTask);
        RequestResult requestResult = requestBudget.Complete(RequestStatus.TimedOut);
        Assert.Equal(
            TimeSpan.FromSeconds(13),
            delayTimeSpan);
        Assert.Single(hybridHttpMessageHandler.RequestBodyStrings);
        Assert.Equal(
            0,
            requestResult.HttpAttemptCountInt);
    }
}
