namespace HybridLlmEvaluation;

public sealed record CalibrationDisagreement(
    string CaseIdString,
    string CriterionString,
    int HumanRatingInt,
    int? JudgeRatingInt,
    int? DifferenceInt,
    RatingStatus RatingStatus,
    bool SeriousOverratingBool);
