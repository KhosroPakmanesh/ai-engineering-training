namespace LlmBenchmarking;

// Record the comparison setup without including credentials.
public sealed record BenchmarkReport(
    DateTimeOffset RunDateTimeOffset,
    string ProviderString,
    string PromptsSha256String,
    string DatasetSha256String,
    float TemperatureFloat,
    int MaxOutputTokensInt,
    int HttpRetryLimitInt,
    string CostString,
    List<ModelResult> ModelResults);
