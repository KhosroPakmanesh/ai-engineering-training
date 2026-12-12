using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Xunit;

namespace HybridLlmEvaluation;

public sealed class JudgeRequestTests
{
    // The native evaluators have different inputs and the same per-call output limit.
    [Theory]
    [InlineData(
        "<S1>Reason.</S1><S2>5</S2>",
        "stop",
        RatingStatus.Valid)]
    [InlineData(
        "<S1>Reason.</S1>",
        "stop",
        RatingStatus.Missing)]
    [InlineData(
        "<S1>Reason.</S1><S2>five</S2>",
        "stop",
        RatingStatus.Invalid)]
    [InlineData(
        "<S1>Reason.</S1><S2>6</S2>",
        "stop",
        RatingStatus.Invalid)]
    [InlineData(
        "<S1>Reason.</S1><S2>4.5</S2>",
        "stop",
        RatingStatus.Invalid)]
    [InlineData(
        "<S1>Reason.</S1><S2>5</S2>",
        "length",
        RatingStatus.Unavailable)]
    public async Task Native_rubrics_use_their_own_context_and_classify_ratings(
        string judgeReplyString,
        string finishReasonString,
        RatingStatus expectedRatingStatus)
    {
        // Arrange
        var hybridHttpMessageHandler = new HybridHttpMessageHandler((
            indexInt,
            bodyString) =>
            HybridHttpMessageHandler.Reply(
                judgeReplyString,
                finishReasonString));
        var requestBudget = new RequestBudget(
            1,
            0,
            0,
            innerHttpMessageHandler: hybridHttpMessageHandler);
        using var httpClient = new HttpClient(requestBudget);
        using IChatClient iChatClient = new AiClientFactory().CreateClient(
                new ProviderSettings(
                    "OpenRouter",
                    "test-key",
                    "test/judge",
                    new Uri("https://openrouter.ai/api/v1")),
                httpClient)
            .AsBuilder()
            .ConfigureOptions(chatOptions => chatOptions.MaxOutputTokens = JudgeRequest.MaxOutputTokensInt)
            .Use(
                requestBudget.ObserveAsync,
                null)
            .Build();
        var chatConfiguration = new ChatConfiguration(iChatClient);

        // Act
        (JudgeRating groundednessJudgeRating, JudgeRating relevanceJudgeRating) = await JudgeRequest.JudgeAsync(
            "SOURCE-CODE Tari wrote a runbook.",
            "QUESTION-CODE What did Tari add?",
            "ANSWER-CODE Tari wrote a runbook.",
            chatConfiguration,
            "test/judge",
            requestBudget,
            RequestStage.Calibration,
            CancellationToken.None);

        // Assert
        Assert.Equal(
            2,
            hybridHttpMessageHandler.RequestBodyStrings.Count);
        Assert.Contains(
            "SOURCE-CODE",
            hybridHttpMessageHandler.RequestBodyStrings[0]);
        Assert.DoesNotContain(
            "QUESTION-CODE",
            hybridHttpMessageHandler.RequestBodyStrings[0]);
        Assert.Contains(
            "QUESTION-CODE",
            hybridHttpMessageHandler.RequestBodyStrings[1]);
        Assert.DoesNotContain(
            "SOURCE-CODE",
            hybridHttpMessageHandler.RequestBodyStrings[1]);
        Assert.All(
            hybridHttpMessageHandler.RequestBodyStrings,
            bodyString => Assert.Contains(
                "ANSWER-CODE",
                bodyString));
        Assert.Equal(
            expectedRatingStatus,
            groundednessJudgeRating.RatingStatus);
        Assert.Equal(
            expectedRatingStatus,
            relevanceJudgeRating.RatingStatus);
        Assert.Equal(
            800,
            groundednessJudgeRating.RequestResult!.MaxOutputTokensInt);
        Assert.Equal(
            30,
            groundednessJudgeRating.RequestResult.TotalTokenCountLong);
    }
}
