namespace LlmBenchmarking;

// Both models receive this same prompt text.
public sealed record PreparedCase(
    BenchmarkCase BenchmarkCase,
    string PromptString);
