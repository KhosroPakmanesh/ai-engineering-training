using LlmBenchmarking;
using Xunit;

public sealed class MetricsCalculatorTests
{
    // One invalid shape and one failed request must remain visible in the denominators.
    [Fact]
    public void Metrics_include_attempts_and_use_only_available_latency()
    {
        // Arrange
        List<CaseResult> caseResults =
        [
            new(
                "good", "First question?", 2, true, "raw", "stop", null, null, 100, null,
                new CaseScore(true, true, 1, false, true, true)),
            new(
                "bad-shape", "Second question?", 1, false, "[]", "stop", null, null, 300, null,
                new CaseScore(true, false, 0, null, null, false)),
            new(
                "error", "Third question?", 1, true, null, null, null, null, 900, "Provider error", null)
        ];

        // Act
        ModelSummary modelSummary = MetricsCalculator.Calculate(caseResults);

        // Assert
        Assert.Equal(3, modelSummary.AttemptCountInt);
        Assert.Equal(2.0 / 3.0, modelSummary.JsonValidRateDouble);
        Assert.Equal(1.0 / 3.0, modelSummary.ShapeValidRateDouble);
        Assert.Equal(0.25, modelSummary.FactRecallDouble);
        Assert.Equal(0.0, modelSummary.ForbiddenFactRateDouble);
        Assert.Equal(0.5, modelSummary.ExactMatchRateDouble);
        Assert.Equal(1.0 / 3.0, modelSummary.EvidencePassRateDouble);
        Assert.Equal(1.0 / 3.0, modelSummary.ErrorRateDouble);
        Assert.Equal(200, modelSummary.P50MillisecondsDouble);
        Assert.Equal(290, modelSummary.P95MillisecondsDouble);
    }
}
