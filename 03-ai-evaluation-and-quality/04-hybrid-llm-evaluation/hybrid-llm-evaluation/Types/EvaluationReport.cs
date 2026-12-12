namespace HybridLlmEvaluation;

public sealed record EvaluationReport(
    DateTimeOffset RunDateTimeOffset,
    RunModels? RunModels,
    RunFingerprints RunFingerprints,
    string CalibrationStatusString,
    string BenchmarkStatusString,
    List<CalibrationObservation> CalibrationObservations,
    CalibrationSummary? CalibrationSummary,
    List<BenchmarkPair> BenchmarkPairs,
    ReleaseDecision ReleaseDecision,
    List<RequestTotals> RequestTotals);
