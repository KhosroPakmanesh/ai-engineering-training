namespace LlmBenchmarking;

public static class MetricsCalculator
{
    // Count every attempt for reliability and accuracy, including attempts with no scorable answer.
    public static ModelSummary Calculate(List<CaseResult> caseResults)
    {
        int totalInt = caseResults.Count;
        if (totalInt == 0)
        {
            throw new ArgumentException(
                "A summary requires at least one attempted case.",
                nameof(caseResults));
        }

        int validShapeCountInt = caseResults.Count(caseResult => caseResult.CaseScore?.ShapeValidBool == true);
        int validJsonCountInt = caseResults.Count(caseResult => caseResult.CaseScore?.JsonValidBool == true);
        List<double> latencyMillisecondsDoubles = caseResults
            .Where(caseResult => caseResult.ErrorString is null)
            .Select(caseResult => caseResult.LatencyMillisecondsDouble)
            .Order()
            .ToList();

        return new ModelSummary(
            AttemptCountInt: totalInt,
            JsonValidRateDouble: (double)validJsonCountInt / totalInt,
            ShapeValidRateDouble: (double)validShapeCountInt / totalInt,
            FactRecallDouble: Rate(
                caseResults.Sum(caseResult => caseResult.CaseScore?.MatchedFactCountInt ?? 0),
                caseResults.Sum(caseResult => caseResult.ExpectedFactCountInt)),
            ForbiddenFactRateDouble: Rate(
                caseResults.Count(caseResult => caseResult.CaseScore?.ForbiddenFactFoundBool == true),
                validShapeCountInt),
            ExactMatchRateDouble: Rate(
                caseResults.Count(caseResult => caseResult.CaseScore?.ExactMatchBool == true),
                caseResults.Count(caseResult => caseResult.ClosedFormBool)),
            EvidencePassRateDouble:
                (double)caseResults.Count(caseResult => caseResult.CaseScore?.EvidencePassedBool == true) / totalInt,
            ErrorRateDouble: (double)caseResults.Count(caseResult => caseResult.ErrorString is not null) / totalInt,
            P50MillisecondsDouble: Percentile(
                latencyMillisecondsDoubles,
                0.50),
            P95MillisecondsDouble: Percentile(
                latencyMillisecondsDoubles,
                0.95));
    }

    private static double? Rate(
        int numeratorInt,
        int denominatorInt)
    {
        return denominatorInt == 0 ? null : (double)numeratorInt / denominatorInt;
    }

    // Interpolation gives the usual median for an even number of observations.
    private static double? Percentile(
        List<double> latencyMillisecondsDoubles,
        double percentileDouble)
    {
        if (latencyMillisecondsDoubles.Count == 0)
        {
            return null;
        }

        double positionDouble = (latencyMillisecondsDoubles.Count - 1) * percentileDouble;
        int lowerInt = (int)Math.Floor(positionDouble);
        int upperInt = (int)Math.Ceiling(positionDouble);
        return latencyMillisecondsDoubles[lowerInt] + (positionDouble - lowerInt) *
            (latencyMillisecondsDoubles[upperInt] - latencyMillisecondsDoubles[lowerInt]);
    }
}
