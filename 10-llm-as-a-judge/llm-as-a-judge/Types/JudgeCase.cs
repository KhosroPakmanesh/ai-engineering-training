using System.Text.Json.Serialization;

namespace LlmAsAJudge;

// Human scores stay local while the judge rates the saved answer independently.
public sealed record JudgeCase(
    [property: JsonPropertyName("id")] string IdString,
    [property: JsonPropertyName("question")] string QuestionString,
    [property: JsonPropertyName("source")] string SourceString,
    [property: JsonPropertyName("answer")] string AnswerString,
    [property: JsonPropertyName("humanGroundedness")] int HumanGroundednessInt,
    [property: JsonPropertyName("humanRelevance")] int HumanRelevanceInt,
    [property: JsonPropertyName("humanNotes")] string HumanNotesString);
