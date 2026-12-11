using LlmAsAJudge;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Quality;
using Xunit;

public sealed class JudgeRequestTests
{
    // The real evaluators make one request each and keep the human labels out of both prompts.
    [Fact]
    public async Task Native_evaluators_send_only_the_required_case_inputs()
    {
        // Arrange
        var judgeCase = new JudgeCase(
            "case-a",
            "Which database backs Cedar inventory?",
            "Cedar inventory uses PostgreSQL.",
            "Cedar chose PostgreSQL.",
            5,
            5,
            "Human review marker E9");
        List<JudgeCase> judgeCases = [judgeCase];
        JudgeCaseValidator.Validate(judgeCases);
        PreparedJudgeCase preparedJudgeCase = Assert.Single(JudgeRequest.Prepare(judgeCases));
        using var judgeHttpMessageHandler = new JudgeHttpMessageHandler(
            "<S0>Fixture text</S0><S1>The answer is supported.</S1><S2>4</S2>");
        using var httpClient = new HttpClient(judgeHttpMessageHandler);
        using IChatClient iChatClient = new AiClientFactory().CreateClient(
            new ProviderSettings(
                "OpenRouter",
                "test-key",
                "test/judge",
                new Uri("https://openrouter.ai/api/v1")),
            httpClient)
            .AsBuilder()
            .ConfigureOptions(chatOptions => chatOptions.MaxOutputTokens = JudgeRequest.MaxOutputTokensInt)
            .Use(JudgeRequest.CheckResponseAsync, null)
            .Build();
        var chatConfiguration = new ChatConfiguration(iChatClient);

        // Act
        EvaluationResult groundednessEvaluationResult = await JudgeRequest.RequestAsync(
            new GroundednessEvaluator(),
            [],
            preparedJudgeCase.AnswerChatResponse,
            chatConfiguration,
            [preparedJudgeCase.GroundednessEvaluatorContext]);
        EvaluationResult relevanceEvaluationResult = await JudgeRequest.RequestAsync(
            new RelevanceEvaluator(),
            [preparedJudgeCase.QuestionChatMessage],
            preparedJudgeCase.AnswerChatResponse,
            chatConfiguration,
            []);
        CriterionResult groundednessCriterionResult = JudgeScoreReader.Read(
            GroundednessEvaluator.GroundednessMetricName,
            judgeCase.HumanGroundednessInt,
            groundednessEvaluationResult);
        CriterionResult relevanceCriterionResult = JudgeScoreReader.Read(
            RelevanceEvaluator.RelevanceMetricName,
            judgeCase.HumanRelevanceInt,
            relevanceEvaluationResult);

        // Assert
        Assert.Equal(2, judgeHttpMessageHandler.RequestBodyStrings.Count);
        Assert.Contains(judgeCase.SourceString, judgeHttpMessageHandler.RequestBodyStrings[0]);
        Assert.DoesNotContain(judgeCase.QuestionString, judgeHttpMessageHandler.RequestBodyStrings[0]);
        Assert.Contains(judgeCase.QuestionString, judgeHttpMessageHandler.RequestBodyStrings[1]);
        Assert.DoesNotContain(judgeCase.SourceString, judgeHttpMessageHandler.RequestBodyStrings[1]);
        Assert.All(judgeHttpMessageHandler.RequestBodyStrings, requestBodyString =>
        {
            Assert.Contains(judgeCase.AnswerString, requestBodyString);
            Assert.DoesNotContain(judgeCase.HumanNotesString, requestBodyString);
        });
        Assert.Null(groundednessCriterionResult.ErrorString);
        Assert.Null(relevanceCriterionResult.ErrorString);
        Assert.Equal(4, groundednessCriterionResult.JudgeRatingInt);
        Assert.Equal(4, relevanceCriterionResult.JudgeRatingInt);
    }

    // A response that contains the rating tag can still be incomplete at the output limit.
    [Fact]
    public async Task Truncated_judge_reply_is_rejected()
    {
        // Arrange
        using var judgeHttpMessageHandler = new JudgeHttpMessageHandler("<S2>4</S2>", "length");
        using var httpClient = new HttpClient(judgeHttpMessageHandler);
        using IChatClient iChatClient = new AiClientFactory().CreateClient(
            new ProviderSettings(
                "OpenRouter",
                "test-key",
                "test/judge",
                new Uri("https://openrouter.ai/api/v1")),
            httpClient)
            .AsBuilder()
            .Use(JudgeRequest.CheckResponseAsync, null)
            .Build();
        var chatConfiguration = new ChatConfiguration(iChatClient);

        // Act
        // Assert
        InvalidDataException invalidDataException = await Assert.ThrowsAsync<InvalidDataException>(() =>
            JudgeRequest.RequestAsync(
                new RelevanceEvaluator(),
                [new ChatMessage(ChatRole.User, "Which database does it use?")],
                new ChatResponse(new ChatMessage(ChatRole.Assistant, "PostgreSQL.")),
                chatConfiguration,
                []));
        Assert.Contains("truncated", invalidDataException.Message);
        Assert.Single(judgeHttpMessageHandler.RequestBodyStrings);
    }
}
