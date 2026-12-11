namespace LlmBenchmarking;

public static class DatasetValidator
{
    public const int MaximumCaseCountInt = 20;

    // Validate the entire dataset because an error in a later case could waste paid requests.
    public static void Validate(List<BenchmarkCase> benchmarkCases)
    {
        ValidateCaseCount(benchmarkCases);
        ValidateCaseIds(benchmarkCases);
        ValidateCaseContents(benchmarkCases);
    }

    private static void ValidateCaseCount(List<BenchmarkCase> benchmarkCases)
    {
        if (benchmarkCases.Count is < 1 or > MaximumCaseCountInt)
        {
            throw new InvalidDataException($"The dataset must contain 1 to {MaximumCaseCountInt} cases.");
        }
    }

    private static void ValidateCaseIds(List<BenchmarkCase> benchmarkCases)
    {
        var idStrings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (BenchmarkCase benchmarkCase in benchmarkCases)
        {
            if (benchmarkCase is null || string.IsNullOrWhiteSpace(benchmarkCase.IdString) ||
                !idStrings.Add(benchmarkCase.IdString))
            {
                throw new InvalidDataException($"Missing or duplicate case ID: {benchmarkCase?.IdString}.");
            }
        }
    }

    // Each known fact should be visible in the source, and the negative controls should be absent.
    private static void ValidateCaseContents(List<BenchmarkCase> benchmarkCases)
    {
        foreach (BenchmarkCase benchmarkCase in benchmarkCases)
        {
            if (string.IsNullOrWhiteSpace(benchmarkCase.ResumeTextString) ||
                string.IsNullOrWhiteSpace(benchmarkCase.QuestionString))
            {
                throw new InvalidDataException($"Case {benchmarkCase.IdString} needs a resume and question.");
            }

            if (benchmarkCase.ExpectedFactStrings is null || benchmarkCase.ForbiddenFactStrings is null ||
                benchmarkCase.ExpectedFactStrings.Any(factString => string.IsNullOrWhiteSpace(factString) ||
                    !benchmarkCase.ResumeTextString.Contains(factString, StringComparison.OrdinalIgnoreCase)) ||
                benchmarkCase.ForbiddenFactStrings.Any(factString => string.IsNullOrWhiteSpace(factString) ||
                    benchmarkCase.ResumeTextString.Contains(factString, StringComparison.OrdinalIgnoreCase)) ||
                benchmarkCase.ExpectedFactStrings.Distinct(StringComparer.OrdinalIgnoreCase).Count() !=
                    benchmarkCase.ExpectedFactStrings.Count ||
                benchmarkCase.ForbiddenFactStrings.Distinct(StringComparer.OrdinalIgnoreCase).Count() !=
                    benchmarkCase.ForbiddenFactStrings.Count)
            {
                throw new InvalidDataException($"Case {benchmarkCase.IdString} has invalid expected or forbidden facts.");
            }

            if (benchmarkCase.ClosedFormBool &&
                (benchmarkCase.ExpectedAnswerString is null && benchmarkCase.ExpectedFactStrings.Count > 0 ||
                 benchmarkCase.ExpectedAnswerString is not null &&
                 !benchmarkCase.ExpectedFactStrings.Contains(
                     benchmarkCase.ExpectedAnswerString,
                     StringComparer.OrdinalIgnoreCase)))
            {
                throw new InvalidDataException($"Case {benchmarkCase.IdString} has an inconsistent closed-form answer.");
            }
        }
    }
}
