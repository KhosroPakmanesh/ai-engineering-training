using System.Text.Json.Serialization;

namespace TextSimilarityEvaluation;

// Freeze the reference and fact rules while comparing answer wording.
public sealed record SimilarityInput(
    [property: JsonPropertyName("question")] string QuestionString,
    [property: JsonPropertyName("source")] string SourceString,
    [property: JsonPropertyName("reference")] string ReferenceString,
    [property: JsonPropertyName("requiredPhrase")] string RequiredPhraseString,
    [property: JsonPropertyName("forbiddenPhrases")] List<string> ForbiddenPhraseStrings,
    [property: JsonPropertyName("answers")] List<SavedAnswer> SavedAnswers);
