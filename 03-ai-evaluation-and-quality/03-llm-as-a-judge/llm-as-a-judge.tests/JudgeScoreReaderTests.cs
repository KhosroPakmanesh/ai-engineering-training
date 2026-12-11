using LlmAsAJudge;
using Microsoft.Extensions.AI.Evaluation;
using Xunit;

public sealed class JudgeScoreReaderTests
{
    // Failed or malformed judge output must stay unavailable in the agreement calculation.
    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    [InlineData(5.5)]
    public void Missing_or_invalid_ratings_are_reported_as_errors(double? ratingDouble)
    {
        // Arrange
        var evaluationResult = new EvaluationResult(new NumericMetric("Relevance", ratingDouble));

        // Act
        CriterionResult criterionResult = JudgeScoreReader.Read(
            "Relevance",
            4,
            evaluationResult);

        // Assert
        Assert.Equal(4, criterionResult.HumanRatingInt);
        Assert.Null(criterionResult.JudgeRatingInt);
        Assert.NotNull(criterionResult.ErrorString);
    }
}
