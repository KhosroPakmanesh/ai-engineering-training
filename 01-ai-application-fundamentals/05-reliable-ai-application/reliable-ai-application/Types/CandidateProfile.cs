using System.Text.Json.Serialization;

// The proposed profile keeps the calculator's total beside the source-backed roles.
public sealed record CandidateProfile(
    [property: JsonPropertyName("name")] string NameString,
    [property: JsonPropertyName("phone")] string? PhoneString,
    [property: JsonPropertyName("roles")] List<ProfileRole> ProfileRoles,
    [property: JsonPropertyName("experienceMonths")] int? ExperienceMonthsInt,
    [property: JsonPropertyName("requirementStatus")] string RequirementStatusString);
