namespace TextSimilarityEvaluation;

// Keep both text scores and the task-specific check visible beside the answer.
public sealed record SimilarityResult(
    SavedAnswer SavedAnswer,
    SimilarityScores SimilarityScores,
    bool FactPassedBool);
