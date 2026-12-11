using System.Text.Json;
using Json.Schema;

public static class ProfileSchemaValidator
{
    // Check the original response so conversion cannot hide extra fields or ambiguous JSON.
    public static void Validate(
        string profileString,
        JsonSchema profileJsonSchema)
    {
        using JsonDocument profileJsonDocument = JsonDocument.Parse(
            profileString,
            new JsonDocumentOptions
            {
                AllowDuplicateProperties = false
            });
        EvaluationResults evaluationResults = profileJsonSchema.Evaluate(
            profileJsonDocument.RootElement,
            new EvaluationOptions
            {
                OutputFormat = OutputFormat.List
            });
        if (!evaluationResults.IsValid)
        {
            throw new InvalidDataException(string.Join(
                Environment.NewLine,
                ReadErrors(evaluationResults)));
        }
    }

    // Include each field path so learners can find the failed schema rule.
    private static IEnumerable<string> ReadErrors(EvaluationResults evaluationResults)
    {
        if (evaluationResults.Errors is not null)
        {
            string pathString = evaluationResults.InstanceLocation.ToString();
            foreach (KeyValuePair<string, string> errorKeyValuePair in evaluationResults.Errors)
            {
                yield return $"Profile schema {(pathString.Length == 0 ? "$" : pathString)}: {errorKeyValuePair.Value}";
            }
        }

        if (evaluationResults.Details is not null)
        {
            foreach (EvaluationResults detailEvaluationResults in evaluationResults.Details)
            {
                foreach (string errorString in ReadErrors(detailEvaluationResults))
                {
                    yield return errorString;
                }
            }
        }
    }
}
