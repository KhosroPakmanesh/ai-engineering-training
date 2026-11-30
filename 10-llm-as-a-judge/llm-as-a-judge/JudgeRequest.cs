using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Quality;

namespace LlmAsAJudge;

public static class JudgeRequest
{
    public const int MaxOutputTokensInt = 800;

    // Prepare every saved answer before the first judge request.
    public static List<PreparedJudgeCase> Prepare(List<JudgeCase> judgeCases)
    {
        return judgeCases.Select(judgeCase => new PreparedJudgeCase(
            judgeCase,
            new ChatMessage(ChatRole.User, judgeCase.QuestionString),
            new ChatResponse(new ChatMessage(ChatRole.Assistant, judgeCase.AnswerString)),
            new GroundednessEvaluatorContext(judgeCase.SourceString))).ToList();
    }

    // Use a separate deadline for each native evaluator request.
    public static async Task<EvaluationResult> RequestAsync(
        IEvaluator iEvaluator,
        List<ChatMessage> chatMessages,
        ChatResponse answerChatResponse,
        ChatConfiguration chatConfiguration,
        List<EvaluationContext> evaluationContexts,
        CancellationToken cancellationToken = default)
    {
        using var deadlineCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadlineCancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(AiClientFactory.RequestTimeoutSeconds));
        return await iEvaluator.EvaluateAsync(
            chatMessages,
            answerChatResponse,
            chatConfiguration,
            evaluationContexts,
            deadlineCancellationTokenSource.Token);
    }

    // Reject a cut-short or empty judge reply before a partial rating can be parsed.
    internal static async Task<ChatResponse> CheckResponseAsync(
        IEnumerable<ChatMessage> chatMessages,
        ChatOptions? chatOptions,
        IChatClient innerIChatClient,
        CancellationToken cancellationToken)
    {
        ChatResponse chatResponse = await innerIChatClient.GetResponseAsync(
            chatMessages,
            chatOptions,
            cancellationToken);
        if (chatResponse.FinishReason == ChatFinishReason.Length || string.IsNullOrWhiteSpace(chatResponse.Text))
        {
            throw new InvalidDataException("The judge returned a truncated or empty response.");
        }

        return chatResponse;
    }
}
