namespace HybridLlmEvaluation;

public enum EvidenceStatus
{
    Unavailable,
    Missing,
    QuoteNotFound,
    ExactWithoutAllAnchors,
    ExactAndAnchored,
    CorrectAbstention,
    UnexpectedQuote
}
