namespace LlmAsAJudge;

// Keep the comparison paired with the exact question, answer, and source reviewed.
public sealed record JudgeCaseResult(
    JudgeCase JudgeCase,
    CriterionResult GroundednessCriterionResult,
    CriterionResult RelevanceCriterionResult);
