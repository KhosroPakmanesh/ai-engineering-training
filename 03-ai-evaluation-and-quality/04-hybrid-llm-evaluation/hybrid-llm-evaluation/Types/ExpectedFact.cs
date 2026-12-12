using System.Text.Json.Serialization;

namespace HybridLlmEvaluation;

public sealed record ExpectedFact(
    [property: JsonPropertyName("name"), JsonRequired] string NameString,
    [property: JsonPropertyName("phrases"), JsonRequired] List<string> PhraseStrings);
