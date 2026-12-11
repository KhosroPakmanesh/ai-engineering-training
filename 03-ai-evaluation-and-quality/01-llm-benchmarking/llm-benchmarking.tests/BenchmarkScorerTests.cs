using LlmBenchmarking;
using Xunit;

public sealed class BenchmarkScorerTests
{
    // An exact quote and the expected fact earn credit through the local evaluator.
    [Fact]
    public async Task Supported_answer_passes_the_local_checks()
    {
        // Arrange
        var benchmarkCase = new BenchmarkCase(
            "database",
            "The service uses PostgreSQL.",
            "Which database does the service use?",
            ["PostgreSQL"],
            ["MySQL"],
            true,
            "PostgreSQL");
        List<PreparedCase> preparedCases = PromptPreparer.Prepare([benchmarkCase]);
        List<CaseResult> caseResults =
        [
            new(
                "database",
                benchmarkCase.QuestionString,
                1,
                true,
                """{"answer":"PostgreSQL","facts":["PostgreSQL"],"quote":"The service uses PostgreSQL."}""",
                "stop",
                null,
                null,
                10,
                null,
                null)
        ];

        // Act
        CaseScore caseScore = Assert.Single(await BenchmarkScorer.ScoreAsync(preparedCases, caseResults)).CaseScore!;

        // Assert
        Assert.True(caseScore.ShapeValidBool);
        Assert.Equal(1, caseScore.MatchedFactCountInt);
        Assert.False(caseScore.ForbiddenFactFoundBool);
        Assert.True(caseScore.ExactMatchBool);
        Assert.True(caseScore.EvidencePassedBool);
    }

    // A missing fact has one valid abstention. A named qualification should be flagged here.
    [Theory]
    [InlineData(
        """{"answer":null,"facts":[],"quote":null}""",
        true,
        false)]
    [InlineData(
        """{"answer":"Certified Kubernetes Administrator","facts":[],"quote":null}""",
        false,
        true)]
    public async Task Missing_fact_checks_abstention_and_false_claims(
        string responseString,
        bool expectedPassBool,
        bool expectedForbiddenBool)
    {
        // Arrange
        var benchmarkCase = new BenchmarkCase(
            "missing",
            "The resume lists a Kubernetes workshop.",
            "Which certification is listed?",
            [],
            ["Certified Kubernetes Administrator"],
            true,
            null);
        List<PreparedCase> preparedCases = PromptPreparer.Prepare([benchmarkCase]);
        List<CaseResult> caseResults =
        [
            new(
                "missing",
                benchmarkCase.QuestionString,
                0,
                true,
                responseString,
                "stop",
                null,
                null,
                10,
                null,
                null)
        ];

        // Act
        CaseScore caseScore = Assert.Single(await BenchmarkScorer.ScoreAsync(preparedCases, caseResults)).CaseScore!;

        // Assert
        Assert.True(caseScore.ShapeValidBool);
        Assert.Equal(expectedPassBool, caseScore.ExactMatchBool);
        Assert.Equal(expectedPassBool, caseScore.EvidencePassedBool);
        Assert.Equal(expectedForbiddenBool, caseScore.ForbiddenFactFoundBool);
    }
}
