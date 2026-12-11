using System.Text.Json.Serialization;

// A role ID identifies the original facts and achievement excerpts.
public sealed record ResumeRole(
    [property: JsonPropertyName("id"), JsonRequired] string IdString,
    [property: JsonPropertyName("employer"), JsonRequired] string EmployerString,
    [property: JsonPropertyName("title"), JsonRequired] string TitleString,
    [property: JsonPropertyName("skills"), JsonRequired] List<string> SkillStrings,
    [property: JsonPropertyName("startDate")] DateOnly? StartDateOnly,
    [property: JsonPropertyName("endDate")] DateOnly? EndDateOnly,
    [property: JsonPropertyName("isCurrent"), JsonRequired] bool IsCurrentBool,
    [property: JsonPropertyName("highlights"), JsonRequired] List<string> HighlightStrings);
