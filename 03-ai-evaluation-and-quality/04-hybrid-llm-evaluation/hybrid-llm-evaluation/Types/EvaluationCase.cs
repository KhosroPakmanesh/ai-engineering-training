using System.Text.Json.Serialization;

namespace HybridLlmEvaluation;

public sealed record EvaluationCase(
    [property: JsonPropertyName("id"), JsonRequired] string IdString,
    [property: JsonPropertyName("kind"), JsonRequired] EvaluationCaseKind EvaluationCaseKind,
    [property: JsonPropertyName("source"), JsonRequired] string SourceString,
    [property: JsonPropertyName("question"), JsonRequired] string QuestionString,
    [property: JsonPropertyName("referenceAnswer"), JsonRequired] string? ReferenceAnswerString,
    [property: JsonPropertyName("expectedFacts"), JsonRequired] List<ExpectedFact> ExpectedFacts,
    [property: JsonPropertyName("forbiddenPhrases"), JsonRequired] List<string> ForbiddenPhraseStrings,
    [property: JsonPropertyName("evidenceAnchors"), JsonRequired] List<string> EvidenceAnchorStrings,
    [property: JsonPropertyName("acceptedAnswers"), JsonRequired] List<string> AcceptedAnswerStrings);
