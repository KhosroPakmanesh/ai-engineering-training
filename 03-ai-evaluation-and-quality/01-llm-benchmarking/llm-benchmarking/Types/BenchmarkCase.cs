using System.Text.Json.Serialization;

namespace LlmBenchmarking;

// These answers stay local and guide the checks after the model replies.
public sealed record BenchmarkCase(
    [property: JsonPropertyName("id")] string IdString,
    [property: JsonPropertyName("resumeText")] string ResumeTextString,
    [property: JsonPropertyName("question")] string QuestionString,
    [property: JsonPropertyName("expectedFacts")] List<string> ExpectedFactStrings,
    [property: JsonPropertyName("forbiddenFacts")] List<string> ForbiddenFactStrings,
    [property: JsonRequired, JsonPropertyName("closedForm")] bool ClosedFormBool,
    [property: JsonRequired, JsonPropertyName("expectedAnswer")] string? ExpectedAnswerString);
