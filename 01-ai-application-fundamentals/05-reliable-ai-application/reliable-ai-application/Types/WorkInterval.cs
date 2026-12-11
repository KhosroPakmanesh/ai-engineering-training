using System.Text.Json.Serialization;

// The start day is covered, and the end day is outside the work interval.
public sealed record WorkInterval(
    [property: JsonPropertyName("startDate")] DateOnly StartDateOnly,
    [property: JsonPropertyName("endDate")] DateOnly EndDateOnly);
