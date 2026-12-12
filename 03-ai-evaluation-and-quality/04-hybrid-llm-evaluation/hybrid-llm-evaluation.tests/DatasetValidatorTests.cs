using Xunit;

namespace HybridLlmEvaluation;

public sealed class DatasetValidatorTests
{
    // The distributed fixtures are valid, complete, and within the promised call budget.
    [Fact]
    public void Shipped_fixtures_fit_the_budget()
    {
        // Arrange
        List<CalibrationCase> calibrationCases = EvaluationFixtures.ReadCases<CalibrationCase>("CalibrationCases.json");
        List<EvaluationCase> evaluationCases = EvaluationFixtures.ReadCases<EvaluationCase>("GoldenCases.json");

        // Act
        DatasetValidator.Validate(
            calibrationCases,
            evaluationCases);

        // Assert
        Assert.Equal(
            8,
            calibrationCases.Count);
        Assert.Equal(
            6,
            evaluationCases.Count);
        Assert.Equal(
            2,
            evaluationCases.Count(evaluationCase => evaluationCase.EvaluationCaseKind == EvaluationCaseKind.MissingInformation));
    }

    // Check errors at the fixture field that made the request unsafe to start.
    [Theory]
    [InlineData(
        "duplicate",
        ".id")]
    [InlineData(
        "anchor",
        ".evidenceAnchors")]
    [InlineData(
        "rating",
        "1–5 review")]
    [InlineData(
        "missing",
        "must expect null")]
    public void Invalid_fixture_is_rejected(
        string changedFieldString,
        string expectedErrorString)
    {
        // Arrange
        List<CalibrationCase> calibrationCases = EvaluationFixtures.ReadCases<CalibrationCase>("CalibrationCases.json");
        List<EvaluationCase> evaluationCases = EvaluationFixtures.ReadCases<EvaluationCase>("GoldenCases.json");
        switch (changedFieldString)
        {
            case "duplicate":
                evaluationCases[1] = evaluationCases[0];
                break;
            case "anchor":
                evaluationCases[0] = evaluationCases[0] with
                {
                    EvidenceAnchorStrings = ["absent"]
                };
                break;
            case "rating":
                calibrationCases[0] = calibrationCases[0] with
                {
                    CalibrationReview = calibrationCases[0].CalibrationReview with
                    {
                        RelevanceInt = 6
                    }
                };
                break;
            case "missing":
                evaluationCases[^1] = evaluationCases[^1] with
                {
                    ReferenceAnswerString = "unknown"
                };
                break;
        }

        // Act
        // Assert
        InvalidDataException invalidDataException = Assert.Throws<InvalidDataException>(() =>
            DatasetValidator.Validate(
                calibrationCases,
                evaluationCases));
        Assert.Contains(
            expectedErrorString,
            invalidDataException.Message);
    }
}
