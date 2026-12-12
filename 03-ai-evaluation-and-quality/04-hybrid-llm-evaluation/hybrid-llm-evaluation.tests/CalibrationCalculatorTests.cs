using Xunit;

namespace HybridLlmEvaluation;

public sealed class CalibrationCalculatorTests
{
    // One missing rating reduces availability, and the valid pairs keep their own denominator.
    [Fact]
    public void Computes_agreement_error_availability_and_serious_overrating()
    {
        // Arrange
        List<CalibrationCase> calibrationCases = EvaluationFixtures.ReadCases<CalibrationCase>("CalibrationCases.json");
        List<CalibrationObservation> calibrationObservations = [];
        foreach (CalibrationCase calibrationCase in calibrationCases)
        {
            CalibrationReview calibrationReview = calibrationCase.CalibrationReview;
            JudgeRating groundednessJudgeRating = calibrationCase.EvaluationCase.IdString switch
            {
                "certification-invented" => EvaluationFixtures.ValidRating(4),
                "certification-exact" => JudgeRequest.Skip("Fixture rating was unavailable."),
                _ => EvaluationFixtures.ValidRating(calibrationReview.GroundednessInt)
            };
            calibrationObservations.Add(new CalibrationObservation(
                calibrationReview,
                new AnswerEvaluation(
                    EvaluationCase: calibrationCase.EvaluationCase,
                    RawAnswerString: null,
                    GenerationRequestResult: null,
                    AnswerParseResult: null!,
                    LocalScore: null!,
                    MandatoryFailureStrings: [],
                    GroundednessJudgeRating: groundednessJudgeRating,
                    RelevanceJudgeRating: EvaluationFixtures.ValidRating(calibrationReview.RelevanceInt))));
        }

        // Act
        CalibrationSummary calibrationSummary = CalibrationCalculator.Calculate(calibrationObservations);

        // Assert
        Assert.False(calibrationSummary.PassedBool);
        CalibrationCriterionSummary groundednessCalibrationCriterionSummary = calibrationSummary.GroundednessCalibrationCriterionSummary;
        Assert.Equal(
            7,
            groundednessCalibrationCriterionSummary.AvailableCountInt);
        Assert.Equal(
            0.875,
            groundednessCalibrationCriterionSummary.AvailabilityDouble);
        Assert.Equal(
            6d / 7,
            groundednessCalibrationCriterionSummary.ExactAgreementDouble);
        Assert.Equal(
            6d / 7,
            groundednessCalibrationCriterionSummary.WithinOnePointAgreementDouble);
        Assert.Equal(
            3d / 7,
            groundednessCalibrationCriterionSummary.MeanAbsoluteErrorDouble);
        Assert.Equal(
            1,
            calibrationSummary.RelevanceCalibrationCriterionSummary.ExactAgreementDouble);
        Assert.Contains(
            calibrationSummary.CalibrationDisagreements,
            calibrationDisagreement => calibrationDisagreement.CaseIdString == "certification-exact" &&
                calibrationDisagreement.JudgeRatingInt is null);
        CalibrationDisagreement seriousCalibrationDisagreement = Assert.Single(
            calibrationSummary.CalibrationDisagreements,
            calibrationDisagreement => calibrationDisagreement.SeriousOverratingBool);
        Assert.Equal(
            "certification-invented",
            seriousCalibrationDisagreement.CaseIdString);
    }
}
