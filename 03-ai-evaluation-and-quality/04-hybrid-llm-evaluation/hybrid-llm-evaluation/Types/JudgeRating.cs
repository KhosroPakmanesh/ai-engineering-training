namespace HybridLlmEvaluation;

public sealed record JudgeRating(
    RatingStatus RatingStatus,
    int? RatingInt,
    string? ExplanationString,
    List<string> DiagnosticStrings,
    RequestResult? RequestResult);
