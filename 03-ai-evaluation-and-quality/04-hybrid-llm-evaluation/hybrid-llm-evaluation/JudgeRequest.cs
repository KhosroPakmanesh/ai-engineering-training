using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Quality;

namespace HybridLlmEvaluation;

internal static class JudgeRequest
{
    public const int MaxOutputTokensInt = 800;

    // Each criterion receives only the public text it needs.
    public static async Task<(JudgeRating GroundednessJudgeRating, JudgeRating RelevanceJudgeRating)> JudgeAsync(
        string sourceString,
        string questionString,
        string answerString,
        ChatConfiguration chatConfiguration,
        string modelString,
        RequestBudget requestBudget,
        RequestStage requestStage,
        CancellationToken cancellationToken)
    {
        var answerChatResponse = new ChatResponse(new ChatMessage(
            ChatRole.Assistant,
            answerString));

        JudgeRating groundednessJudgeRating = await RequestAsync(
            new GroundednessEvaluator(),
            GroundednessEvaluator.GroundednessMetricName,
            [],
            answerChatResponse,
            [new GroundednessEvaluatorContext(sourceString)],
            chatConfiguration,
            modelString,
            requestBudget,
            requestStage,
            cancellationToken);

        JudgeRating relevanceJudgeRating = await RequestAsync(
            new RelevanceEvaluator(),
            RelevanceEvaluator.RelevanceMetricName,
            [new ChatMessage(
                ChatRole.User,
                questionString)],
            answerChatResponse,
            [],
            chatConfiguration,
            modelString,
            requestBudget,
            requestStage,
            cancellationToken);

        return (groundednessJudgeRating, relevanceJudgeRating);
    }

    // A provider error for one rubric should leave the other rubric available.
    private static async Task<JudgeRating> RequestAsync(
        IEvaluator iEvaluator,
        string criterionString,
        List<ChatMessage> chatMessages,
        ChatResponse answerChatResponse,
        List<EvaluationContext> evaluationContexts,
        ChatConfiguration chatConfiguration,
        string modelString,
        RequestBudget requestBudget,
        RequestStage requestStage,
        CancellationToken cancellationToken)
    {
        if (!requestBudget.TryBegin(
                requestStage,
                modelString))
        {
            return Skip("The judge request budget for this stage is exhausted.");
        }

        using var deadlineCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadlineCancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(AiClientFactory.RequestTimeoutSeconds));
        EvaluationResult evaluationResult;
        try
        {
            evaluationResult = await iEvaluator.EvaluateAsync(
                chatMessages,
                answerChatResponse,
                chatConfiguration,
                evaluationContexts,
                deadlineCancellationTokenSource.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Unavailable(requestBudget.Complete(
                RequestStatus.TimedOut,
                $"The judge request exceeded the {AiClientFactory.RequestTimeoutSeconds}-second deadline."));
        }
        catch (Exception errorException) when (errorException is not OperationCanceledException)
        {
            return Unavailable(requestBudget.Complete(
                RequestStatus.RequestFailed,
                errorException.Message));
        }

        RequestResult requestResult = requestBudget.Complete(RequestStatus.Completed);
        if (requestResult.FinishReasonString == ChatFinishReason.Length.ToString())
        {
            return Unavailable(requestResult with
            {
                RequestStatus = RequestStatus.InvalidResponse,
                ErrorString = "The judge reply ended at the output token limit."
            });
        }

        if (string.IsNullOrWhiteSpace(requestResult.RawResponseString))
        {
            return new JudgeRating(
                RatingStatus.Missing,
                null,
                null,
                ["The judge returned no rating text."],
                requestResult with
                {
                    RequestStatus = RequestStatus.InvalidResponse,
                    ErrorString = "The judge returned no rating text."
                });
        }

        return JudgeRatingReader.Read(
            criterionString,
            evaluationResult,
            requestResult,
            requestBudget);
    }

    // Skipped ratings carry a reason and spend no requests.
    public static JudgeRating Skip(string reasonString)
    {
        return new JudgeRating(
            RatingStatus.Skipped,
            null,
            null,
            [reasonString],
            null);
    }

    private static JudgeRating Unavailable(RequestResult requestResult)
    {
        return new JudgeRating(
            RatingStatus.Unavailable,
            null,
            null,
            [],
            requestResult);
    }
}
