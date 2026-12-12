namespace HybridLlmEvaluation;

public sealed record RequestResult(
    RequestStatus RequestStatus,
    string? RawResponseString,
    string? FinishReasonString,
    long? InputTokenCountLong,
    long? OutputTokenCountLong,
    long? TotalTokenCountLong,
    double? LatencyMillisecondsDouble,
    int ModelCallCountInt,
    int HttpAttemptCountInt,
    string? PromptSha256String,
    float? TemperatureFloat,
    int? MaxOutputTokensInt,
    string? ErrorString);
