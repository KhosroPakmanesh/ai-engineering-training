using Microsoft.Extensions.AI.Evaluation;

namespace HybridLlmEvaluation;

internal static class JudgeRatingReader
{
    // Use the native numeric metric for the rating and keep the evaluator's reason.
    public static JudgeRating Read(
        string criterionString,
        EvaluationResult evaluationResult,
        RequestResult requestResult,
        RequestBudget requestBudget)
    {
        evaluationResult.Metrics.TryGetValue(
            criterionString,
            out EvaluationMetric? evaluationMetric);
        List<EvaluationDiagnostic> evaluationDiagnostics = (evaluationMetric?.Diagnostics ?? []).ToList();
        List<string> diagnosticStrings = evaluationDiagnostics.Select(evaluationDiagnostic =>
            requestBudget.Redact(evaluationDiagnostic.Message)!).ToList();

        double? valueDouble = (evaluationMetric as NumericMetric)?.Value;
        RatingStatus ratingStatus;
        if (valueDouble is double ratingDouble && double.IsFinite(ratingDouble) &&
            ratingDouble is >= 1 and <= 5 && ratingDouble == Math.Truncate(ratingDouble) &&
            !evaluationDiagnostics.Any(evaluationDiagnostic => evaluationDiagnostic.Severity == EvaluationDiagnosticSeverity.Error))
        {
            ratingStatus = RatingStatus.Valid;
        }
        else if (valueDouble.HasValue ||
            (evaluationMetric is not null && evaluationMetric is not NumericMetric) ||
            HasScoreText(requestResult.RawResponseString))
        {
            ratingStatus = RatingStatus.Invalid;
        }
        else
        {
            ratingStatus = RatingStatus.Missing;
        }

        return new JudgeRating(
            RatingStatus: ratingStatus,
            RatingInt: ratingStatus == RatingStatus.Valid ? (int)valueDouble!.Value : null,
            ExplanationString: requestBudget.Redact(evaluationMetric?.Reason),
            DiagnosticStrings: diagnosticStrings,
            RequestResult: requestResult);
    }

    // The pinned rubrics put the rating in S2. Use it only to tell a missing value from an invalid one.
    private static bool HasScoreText(string? responseString)
    {
        if (responseString is null)
        {
            return false;
        }

        const string startTagString = "<S2>";
        int startTagIndexInt = responseString.IndexOf(
            startTagString,
            StringComparison.OrdinalIgnoreCase);
        if (startTagIndexInt < 0)
        {
            return responseString.Contains(
                "<S2",
                StringComparison.OrdinalIgnoreCase);
        }

        int valueStartIndexInt = startTagIndexInt + startTagString.Length;
        int endTagIndexInt = responseString.IndexOf(
            "</S2>",
            valueStartIndexInt,
            StringComparison.OrdinalIgnoreCase);
        string valueString = endTagIndexInt < 0
            ? responseString[valueStartIndexInt..]
            : responseString[valueStartIndexInt..endTagIndexInt];
        return !string.IsNullOrWhiteSpace(valueString);
    }
}
