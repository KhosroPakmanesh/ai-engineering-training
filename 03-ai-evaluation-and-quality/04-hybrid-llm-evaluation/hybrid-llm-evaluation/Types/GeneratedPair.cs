namespace HybridLlmEvaluation;

internal sealed record GeneratedPair(
    PreparedCase PreparedCase,
    RequestResult BaselineRequestResult,
    RequestResult CandidateRequestResult);
