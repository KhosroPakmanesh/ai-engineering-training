namespace HybridLlmEvaluation;

public sealed record CalibrationCriterionSummary(
    string CriterionString,
    int ExpectedCountInt,
    int AvailableCountInt,
    double? AvailabilityDouble,
    double? ExactAgreementDouble,
    double? WithinOnePointAgreementDouble,
    double? MeanAbsoluteErrorDouble);
