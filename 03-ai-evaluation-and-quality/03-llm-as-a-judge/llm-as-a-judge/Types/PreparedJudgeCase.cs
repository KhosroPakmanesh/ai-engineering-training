using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation.Quality;

namespace LlmAsAJudge;

// Both evaluators use the same saved response and receive their own required input.
public sealed record PreparedJudgeCase(
    JudgeCase JudgeCase,
    ChatMessage QuestionChatMessage,
    ChatResponse AnswerChatResponse,
    GroundednessEvaluatorContext GroundednessEvaluatorContext);
