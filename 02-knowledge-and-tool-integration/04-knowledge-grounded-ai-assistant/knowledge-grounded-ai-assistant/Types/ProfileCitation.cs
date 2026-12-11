using System.Text.Json.Serialization;

namespace ResumeKnowledgeAssistant;

public sealed record ProfileCitation(
    [property: JsonPropertyName("sourceId")] string SourceIdString,
    [property: JsonPropertyName("skills")] List<string> SkillStrings);
