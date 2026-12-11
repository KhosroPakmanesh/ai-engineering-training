namespace LlmBenchmarking;

// Save each attempt so failed requests and rejected replies remain visible.
public sealed record CaseResult(
    string CaseIdString,
    string QuestionString,
    int ExpectedFactCountInt,
    bool ClosedFormBool,
    string? RawResponseString,
    string? FinishReasonString,
    long? InputTokenCountLong,
    long? OutputTokenCountLong,
    double LatencyMillisecondsDouble,
    string? ErrorString,
    CaseScore? CaseScore);
