using System.Text.Json.Serialization;

namespace TextSimilarityEvaluation;

// Saved text makes the exercise repeatable.
public sealed record SavedAnswer(
    [property: JsonPropertyName("id")] string IdString,
    [property: JsonPropertyName("answer")] string AnswerString);
