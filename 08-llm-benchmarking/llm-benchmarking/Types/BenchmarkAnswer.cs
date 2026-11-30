namespace LlmBenchmarking;

// A valid answer has all three fields, including null fields for missing information.
public sealed record BenchmarkAnswer(
    string? AnswerString,
    List<string> FactStrings,
    string? QuoteString);
