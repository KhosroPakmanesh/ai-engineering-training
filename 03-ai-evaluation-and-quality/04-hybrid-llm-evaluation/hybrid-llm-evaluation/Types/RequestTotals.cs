namespace HybridLlmEvaluation;

public sealed record RequestTotals(
    RequestStage RequestStage,
    int ModelCallLimitInt,
    int HttpAttemptLimitInt,
    int ModelCallCountInt,
    int HttpAttemptCountInt);
