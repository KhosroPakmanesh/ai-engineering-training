namespace LlmAsAJudge;

// A missing judge score is an evaluation failure, not a disagreement.
public sealed record CriterionResult(
    string CriterionString,
    int HumanRatingInt,
    int? JudgeRatingInt,
    string? ReasonString,
    string? ErrorString);
