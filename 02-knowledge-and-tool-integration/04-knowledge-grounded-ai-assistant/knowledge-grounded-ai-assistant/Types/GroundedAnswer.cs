using System.Text.Json.Serialization;

namespace ResumeKnowledgeAssistant;

public sealed record GroundedAnswer(
    [property: JsonPropertyName("status")] string StatusString,
    [property: JsonPropertyName("documentEvidence")] List<DocumentCitation> DocumentCitations,
    [property: JsonPropertyName("profileEvidence")] List<ProfileCitation> ProfileCitations)
{
    public const string AnsweredString = "answered";
    public const string InsufficientEvidenceString = "insufficient_evidence";
}
