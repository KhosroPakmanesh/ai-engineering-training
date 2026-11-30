namespace LlmBenchmarking;

// Keep the summary beside the cases it describes.
public sealed record ModelResult(
    string ModelString,
    ModelSummary ModelSummary,
    List<CaseResult> CaseResults);
