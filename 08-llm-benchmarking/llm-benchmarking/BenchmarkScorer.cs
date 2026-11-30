using Microsoft.Agents.AI;
using Microsoft.Extensions.AI.Evaluation;

namespace LlmBenchmarking;

public static class BenchmarkScorer
{
    // Match each result to its case so a failed request cannot shift the later answers.
    public static async Task<List<CaseResult>> ScoreAsync(
        List<PreparedCase> preparedCases,
        List<CaseResult> caseResults)
    {
        Dictionary<string, BenchmarkCase> benchmarkCasesDictionary = preparedCases.ToDictionary(
            preparedCase => preparedCase.BenchmarkCase.IdString,
            preparedCase => preparedCase.BenchmarkCase);
        var scoredCaseResults = new List<CaseResult>();
        foreach (CaseResult caseResult in caseResults)
        {
            CaseScore? caseScore = null;
            if (caseResult.ErrorString is null)
            {
                BenchmarkCase benchmarkCase = benchmarkCasesDictionary[caseResult.CaseIdString];
                caseScore = await ScoreAnswerAsync(
                    benchmarkCase,
                    caseResult.RawResponseString!);
            }

            scoredCaseResults.Add(caseResult with
            {
                CaseScore = caseScore
            });
        }

        return scoredCaseResults;
    }

    // The framework applies named local rules. The fixture supplies the answers and known false claims.
    private static async Task<CaseScore> ScoreAnswerAsync(
        BenchmarkCase benchmarkCase,
        string responseString)
    {
        (bool jsonValidBool, BenchmarkAnswer? benchmarkAnswer) = AnswerParser.Parse(responseString);
        if (benchmarkAnswer is null)
        {
            return new CaseScore(
                JsonValidBool: jsonValidBool,
                ShapeValidBool: false,
                MatchedFactCountInt: 0,
                ForbiddenFactFoundBool: null,
                ExactMatchBool: benchmarkCase.ClosedFormBool ? false : null,
                EvidencePassedBool: false);
        }

        var evalChecks = new List<EvalCheck>
        {
            FunctionEvaluator.Create(
                "avoids_forbidden_facts",
                (EvalItem evalItem) => AvoidsForbiddenFacts(
                    benchmarkCase,
                    benchmarkAnswer)),
            FunctionEvaluator.Create(
                "evidence",
                (EvalItem evalItem) => HasEvidence(
                    benchmarkCase,
                    benchmarkAnswer))
        };
        if (benchmarkCase.ClosedFormBool)
        {
            evalChecks.Add(FunctionEvaluator.Create(
                "exact_match",
                (EvalItem evalItem) => string.Equals(
                    benchmarkAnswer.AnswerString,
                    evalItem.ExpectedOutput,
                    StringComparison.OrdinalIgnoreCase)));
        }

        var localEvaluator = new LocalEvaluator([.. evalChecks]);
        AgentEvaluationResults agentEvaluationResults = await localEvaluator.EvaluateAsync(
        [
            new EvalItem(
                benchmarkCase.QuestionString,
                responseString)
            {
                ExpectedOutput = benchmarkCase.ExpectedAnswerString
            }
        ]);

        EvaluationResult evaluationResult = agentEvaluationResults.Items[0];
        int matchedFactCountInt = benchmarkCase.ExpectedFactStrings.Count(expectedFactString =>
            benchmarkAnswer.FactStrings.Contains(
                expectedFactString,
                StringComparer.OrdinalIgnoreCase));
        return new CaseScore(
            JsonValidBool: true,
            ShapeValidBool: true,
            MatchedFactCountInt: matchedFactCountInt,
            ForbiddenFactFoundBool: !evaluationResult.Get<BooleanMetric>("avoids_forbidden_facts").Value!.Value,
            ExactMatchBool: benchmarkCase.ClosedFormBool
                ? evaluationResult.Get<BooleanMetric>("exact_match").Value!.Value
                : null,
            EvidencePassedBool: evaluationResult.Get<BooleanMetric>("evidence").Value!.Value);
    }

    // These literal controls flag specific claims chosen for this case.
    private static bool AvoidsForbiddenFacts(
        BenchmarkCase benchmarkCase,
        BenchmarkAnswer benchmarkAnswer)
    {
        return benchmarkCase.ForbiddenFactStrings.All(forbiddenFactString =>
            !(benchmarkAnswer.AnswerString?.Contains(
                forbiddenFactString,
                StringComparison.OrdinalIgnoreCase) ?? false) &&
            !benchmarkAnswer.FactStrings.Any(factString => factString.Contains(
                forbiddenFactString,
                StringComparison.OrdinalIgnoreCase)));
    }

    // A missing answer needs no invented facts or quote. Other cases need a quote found in the resume.
    private static bool HasEvidence(
        BenchmarkCase benchmarkCase,
        BenchmarkAnswer benchmarkAnswer)
    {
        if (benchmarkCase.ClosedFormBool && benchmarkCase.ExpectedAnswerString is null)
        {
            return benchmarkAnswer.AnswerString is null && benchmarkAnswer.FactStrings.Count == 0 &&
                benchmarkAnswer.QuoteString is null;
        }

        return benchmarkAnswer.AnswerString is not null && benchmarkAnswer.QuoteString is not null &&
            benchmarkCase.ResumeTextString.Contains(
                benchmarkAnswer.QuoteString,
                StringComparison.Ordinal);
    }
}
