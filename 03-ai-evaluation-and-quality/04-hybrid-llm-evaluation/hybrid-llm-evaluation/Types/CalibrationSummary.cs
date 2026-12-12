namespace HybridLlmEvaluation;

public sealed record CalibrationSummary(
    bool PassedBool,
    CalibrationCriterionSummary GroundednessCalibrationCriterionSummary,
    CalibrationCriterionSummary RelevanceCalibrationCriterionSummary,
    List<CalibrationDisagreement> CalibrationDisagreements,
    List<string> ReasonStrings);
