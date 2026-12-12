namespace HybridLlmEvaluation;

public sealed record RunFingerprints(
    string CalibrationDatasetSha256String,
    string GoldenDatasetSha256String,
    string GenerationPromptsSha256String);
