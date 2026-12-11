using System.Text.Json.Serialization;

// The evaluation date closes current roles without depending on the computer's clock.
public sealed record Requirement(
    [property: JsonPropertyName("skill"), JsonRequired] string SkillString,
    [property: JsonPropertyName("minimumMonths"), JsonRequired] int MinimumMonthsInt,
    [property: JsonPropertyName("evaluationDate"), JsonRequired] DateOnly EvaluationDateOnly);
