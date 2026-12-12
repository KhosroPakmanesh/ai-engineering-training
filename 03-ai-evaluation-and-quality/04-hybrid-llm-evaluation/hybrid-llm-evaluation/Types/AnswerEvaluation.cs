namespace HybridLlmEvaluation;

public sealed record AnswerEvaluation(
    EvaluationCase EvaluationCase,
    string? RawAnswerString,
    RequestResult? GenerationRequestResult,
    AnswerParseResult AnswerParseResult,
    LocalScore LocalScore,
    List<string> MandatoryFailureStrings,
    JudgeRating GroundednessJudgeRating,
    JudgeRating RelevanceJudgeRating);
