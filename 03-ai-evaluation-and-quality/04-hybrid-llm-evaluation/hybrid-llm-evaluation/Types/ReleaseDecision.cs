namespace HybridLlmEvaluation;

public sealed record ReleaseDecision(
    ReleaseOutcome ReleaseOutcome,
    List<string> ReasonStrings);
