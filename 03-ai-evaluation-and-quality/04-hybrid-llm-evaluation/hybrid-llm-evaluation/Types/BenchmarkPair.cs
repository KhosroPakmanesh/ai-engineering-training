namespace HybridLlmEvaluation;

public sealed record BenchmarkPair(
    AnswerEvaluation BaselineAnswerEvaluation,
    AnswerEvaluation CandidateAnswerEvaluation);
