using System.Text.Json.Serialization;

// Keep the candidate's stated identity and original roles together.
public sealed record Resume(
    [property: JsonPropertyName("name"), JsonRequired] string NameString,
    [property: JsonPropertyName("phone")] string? PhoneString,
    [property: JsonPropertyName("roles"), JsonRequired] List<ResumeRole> ResumeRoles);
