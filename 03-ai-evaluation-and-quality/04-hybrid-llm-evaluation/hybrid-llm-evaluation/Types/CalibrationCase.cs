using System.Text.Json.Serialization;

namespace HybridLlmEvaluation;

public sealed record CalibrationCase(
    [property: JsonPropertyName("case"), JsonRequired] EvaluationCase EvaluationCase,
    [property: JsonPropertyName("rawAnswer"), JsonRequired] string RawAnswerString,
    [property: JsonPropertyName("review"), JsonRequired] CalibrationReview CalibrationReview);
