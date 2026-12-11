using System.Text.Json.Serialization;

namespace ResumeKnowledgeAssistant;

public sealed record DocumentCitation(
    [property: JsonPropertyName("sourceId")] string SourceIdString,
    [property: JsonPropertyName("quote")] string QuoteString);
