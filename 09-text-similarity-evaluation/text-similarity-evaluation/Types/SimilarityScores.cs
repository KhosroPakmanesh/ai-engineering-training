namespace TextSimilarityEvaluation;

// Both scores describe one saved answer against the same reference.
public sealed record SimilarityScores(
    double F1Double,
    double GleuDouble);
