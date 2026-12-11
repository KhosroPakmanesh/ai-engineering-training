using System.Text.Json;

namespace LlmBenchmarking;

public static class AnswerParser
{
    // Valid JSON can still have the wrong fields or types. Keep both outcomes visible.
    public static (bool JsonValidBool, BenchmarkAnswer? BenchmarkAnswer) Parse(string responseString)
    {
        try
        {
            using JsonDocument jsonDocument = JsonDocument.Parse(responseString);
            JsonElement rootJsonElement = jsonDocument.RootElement;
            if (rootJsonElement.ValueKind != JsonValueKind.Object ||
                rootJsonElement.EnumerateObject().Count() != 3 ||
                !ReadNullableString(
                    rootJsonElement,
                    "answer",
                    out string? answerString) ||
                !ReadNullableString(
                    rootJsonElement,
                    "quote",
                    out string? quoteString) ||
                !rootJsonElement.TryGetProperty(
                    "facts",
                    out JsonElement factsJsonElement) ||
                factsJsonElement.ValueKind != JsonValueKind.Array)
            {
                return (true, null);
            }

            var factStrings = new List<string>();
            foreach (JsonElement factJsonElement in factsJsonElement.EnumerateArray())
            {
                if (factJsonElement.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(factJsonElement.GetString()))
                {
                    return (true, null);
                }

                factStrings.Add(factJsonElement.GetString()!);
            }

            return (true, new BenchmarkAnswer(
                answerString,
                factStrings,
                quoteString));
        }
        catch (JsonException)
        {
            return (false, null);
        }
    }

    private static bool ReadNullableString(
        JsonElement rootJsonElement,
        string fieldString,
        out string? valueString)
    {
        valueString = null;
        if (!rootJsonElement.TryGetProperty(fieldString, out JsonElement fieldJsonElement) ||
            fieldJsonElement.ValueKind is not (JsonValueKind.Null or JsonValueKind.String))
        {
            return false;
        }

        valueString = fieldJsonElement.GetString();
        return valueString is null || !string.IsNullOrWhiteSpace(valueString);
    }
}
