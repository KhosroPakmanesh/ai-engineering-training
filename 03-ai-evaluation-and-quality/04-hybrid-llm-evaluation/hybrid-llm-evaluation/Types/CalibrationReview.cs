using System.Text.Json.Serialization;

namespace HybridLlmEvaluation;

public sealed record CalibrationReview(
    [property: JsonPropertyName("groundedness"), JsonRequired] int GroundednessInt,
    [property: JsonPropertyName("relevance"), JsonRequired] int RelevanceInt,
    [property: JsonPropertyName("notes"), JsonRequired] string NotesString,
    [property: JsonPropertyName("unsupportedCriticalClaim"), JsonRequired] bool UnsupportedCriticalClaimBool);
