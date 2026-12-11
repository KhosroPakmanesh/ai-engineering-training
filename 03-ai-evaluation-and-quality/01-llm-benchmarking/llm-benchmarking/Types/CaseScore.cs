namespace LlmBenchmarking;

// Keep counts so recall can use the actual number of expected facts.
public sealed record CaseScore(
    bool JsonValidBool,
    bool ShapeValidBool,
    int MatchedFactCountInt,
    bool? ForbiddenFactFoundBool,
    bool? ExactMatchBool,
    bool? EvidencePassedBool);
