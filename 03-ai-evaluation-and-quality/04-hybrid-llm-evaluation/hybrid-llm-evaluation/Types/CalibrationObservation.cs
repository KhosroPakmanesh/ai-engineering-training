namespace HybridLlmEvaluation;

public sealed record CalibrationObservation(
    CalibrationReview CalibrationReview,
    AnswerEvaluation AnswerEvaluation);
