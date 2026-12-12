using System.Text.Json;

namespace HybridLlmEvaluation;

public static class AnswerParser
{
    // Keep an explicit null answer distinct from a reply that cannot be read.
    public static AnswerParseResult Parse(string? responseString)
    {
        if (responseString is null)
        {
            return new AnswerParseResult(
                null,
                null,
                null,
                "No complete reply was available to parse.");
        }

        try
        {
            using JsonDocument answerJsonDocument = JsonDocument.Parse(responseString);
            JsonElement rootJsonElement = answerJsonDocument.RootElement;
            if (rootJsonElement.ValueKind != JsonValueKind.Object ||
                rootJsonElement.EnumerateObject().Count() != 2 ||
                !ReadField(
                    rootJsonElement,
                    "answer",
                    out string? answerString) ||
                !ReadField(
                    rootJsonElement,
                    "quote",
                    out string? quoteString))
            {
                return new AnswerParseResult(
                    true,
                    false,
                    null,
                    "Expected exactly one answer and one quote, each a nonempty string or null.");
            }

            return new AnswerParseResult(
                true,
                true,
                new ParsedAnswer(
                    answerString,
                    quoteString),
                null);
        }
        catch (JsonException)
        {
            return new AnswerParseResult(
                false,
                null,
                null,
                "The full reply could not be read as JSON.");
        }
    }

    private static bool ReadField(
        JsonElement rootJsonElement,
        string nameString,
        out string? valueString)
    {
        valueString = null;
        if (!rootJsonElement.TryGetProperty(
            nameString,
            out JsonElement fieldJsonElement))
        {
            return false;
        }

        if (fieldJsonElement.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (fieldJsonElement.ValueKind == JsonValueKind.String)
        {
            valueString = fieldJsonElement.GetString();
            return !string.IsNullOrWhiteSpace(valueString);
        }

        return false;
    }
}
