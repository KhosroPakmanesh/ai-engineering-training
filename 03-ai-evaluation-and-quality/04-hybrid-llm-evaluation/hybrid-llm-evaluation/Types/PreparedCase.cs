namespace HybridLlmEvaluation;

public sealed record PreparedCase(
    EvaluationCase EvaluationCase,
    string PromptString);
