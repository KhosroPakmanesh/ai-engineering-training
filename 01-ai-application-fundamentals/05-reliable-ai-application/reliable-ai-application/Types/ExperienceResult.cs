using System.Text.Json.Serialization;

// A null total means that the selected dates cannot support a complete calculation.
public sealed record ExperienceResult(
    [property: JsonPropertyName("totalMonths")] int? TotalMonthsInt,
    [property: JsonPropertyName("mergedIntervals")] List<WorkInterval> MergedWorkIntervals);
