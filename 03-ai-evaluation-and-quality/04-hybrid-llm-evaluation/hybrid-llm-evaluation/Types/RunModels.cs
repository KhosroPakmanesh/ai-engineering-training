namespace HybridLlmEvaluation;

public sealed record RunModels(
    string ProviderString,
    string JudgeModelString,
    string? BaselineModelString,
    string? CandidateModelString);
