using System.Text.Json;
using System.Text.Json.Serialization;

namespace HybridLlmEvaluation;

internal static class EvaluationFixtures
{
    // Read fresh copies so each test can change its own cases.
    public static List<T> ReadCases<T>(string fileNameString)
    {
        string caseJsonString = File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory,
            "SampleData",
            fileNameString));
        var jsonSerializerOptions = new JsonSerializerOptions
        {
            Converters =
            {
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
            }
        };
        return JsonSerializer.Deserialize<List<T>>(
            caseJsonString,
            jsonSerializerOptions)!;
    }

    // Give decision tests a valid observed rating without any model calls.
    public static JudgeRating ValidRating(int ratingInt)
    {
        return new JudgeRating(
            RatingStatus.Valid,
            ratingInt,
            "Fixture explanation.",
            [],
            null);
    }
}
