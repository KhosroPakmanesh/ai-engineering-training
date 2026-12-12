namespace HybridLlmEvaluation;

public sealed record LocalScore(
    double? FactRecallDouble,
    List<string> MatchedFactNameStrings,
    List<string> MissingFactNameStrings,
    List<string> ForbiddenPhraseStrings,
    bool? ExactMatchBool,
    EvidenceStatus EvidenceStatus,
    bool? AbstentionCorrectBool,
    double? F1Double,
    double? GleuDouble);
