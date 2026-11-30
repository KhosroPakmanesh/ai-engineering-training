using Microsoft.Extensions.AI.Evaluation;

namespace LlmAsAJudge;

public static class JudgeScoreReader
{
    // Compare only valid integer ratings on the shared 1–5 scale.
    public static CriterionResult Read(
        string criterionString,
        int humanRatingInt,
        EvaluationResult evaluationResult)
    {
        NumericMetric numericMetric = evaluationResult.Get<NumericMetric>(criterionString);
        List<string> errorStrings = (numericMetric.Diagnostics ?? [])
            .Where(evaluationDiagnostic => evaluationDiagnostic.Severity == EvaluationDiagnosticSeverity.Error)
            .Select(evaluationDiagnostic => evaluationDiagnostic.Message)
            .ToList();
        if (errorStrings.Count > 0)
        {
            return new CriterionResult(
                criterionString,
                humanRatingInt,
                null,
                numericMetric.Reason,
                string.Join(" ", errorStrings));
        }

        if (numericMetric.Value is not double ratingDouble || ratingDouble is < 1 or > 5 ||
            ratingDouble != Math.Truncate(ratingDouble))
        {
            return new CriterionResult(
                criterionString,
                humanRatingInt,
                null,
                numericMetric.Reason,
                "The judge returned no usable integer rating from 1 to 5.");
        }

        return new CriterionResult(
            criterionString,
            humanRatingInt,
            (int)ratingDouble,
            numericMetric.Reason,
            null);
    }
}
