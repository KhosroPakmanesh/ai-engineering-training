using System.Text.Json.Serialization;

// The source ID and exact highlight let the reader check the original role.
public sealed record ProfileRole(
    [property: JsonPropertyName("sourceId")] string SourceIdString,
    [property: JsonPropertyName("employer")] string EmployerString,
    [property: JsonPropertyName("title")] string TitleString,
    [property: JsonPropertyName("startDate")] DateOnly? StartDateOnly,
    [property: JsonPropertyName("endDate")] DateOnly? EndDateOnly,
    [property: JsonPropertyName("highlight")] string? HighlightString);
