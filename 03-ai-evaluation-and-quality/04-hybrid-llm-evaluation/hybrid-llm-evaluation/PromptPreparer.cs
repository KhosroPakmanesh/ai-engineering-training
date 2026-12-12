using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace HybridLlmEvaluation;

public static class PromptPreparer
{
    // Reject changes to the schema that would disagree with the lesson's response parser.
    public static JsonElement ReadSchema(string schemaString)
    {
        using JsonDocument schemaJsonDocument = JsonDocument.Parse(
            schemaString,
            new JsonDocumentOptions
            {
                AllowDuplicateProperties = false
            });
        using JsonDocument contractJsonDocument = JsonDocument.Parse(
            """
            {
                "type": "object",
                "properties": {
                    "answer": { "type": ["string", "null"] },
                    "quote": { "type": ["string", "null"] }
                },
                "required": ["answer", "quote"],
                "additionalProperties": false
            }
            """);

        if (!JsonElement.DeepEquals(
            schemaJsonDocument.RootElement,
            contractJsonDocument.RootElement))
        {
            throw new InvalidDataException("AnswerSchema.json must describe the answer and quote contract read by AnswerParser.");
        }

        return schemaJsonDocument.RootElement.Clone();
    }

    // Each model gets the same public source and question without the case's private answer key.
    public static List<PreparedCase> Prepare(
        List<EvaluationCase> evaluationCases,
        string instructionsString)
    {
        if (string.IsNullOrWhiteSpace(instructionsString))
        {
            throw new InvalidDataException("Instructions.txt needs the shared generation instruction.");
        }

        return evaluationCases.Select(evaluationCase => new PreparedCase(
            evaluationCase,
            $"Resume excerpt:\n{evaluationCase.SourceString}\n\nQuestion:\n{evaluationCase.QuestionString}"))
            .ToList();
    }

    // Hash the ordered prompt inputs and generation contract so runs can be compared.
    public static string HashGenerationPrompts(
        string instructionsString,
        JsonElement schemaJsonElement,
        List<PreparedCase> preparedCases)
    {
        return HashText(JsonSerializer.Serialize(new
        {
            instructionsString,
            schemaJsonElement,
            PromptStrings = preparedCases.Select(preparedCase => preparedCase.PromptString)
        }));
    }

    internal static string HashText(string inputString)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(inputString)));
    }
}
