using Xunit;

namespace HybridLlmEvaluation;

public sealed class QualityGateTests
{
    // High judge ratings cannot clear a verified blocker, and low overlap alone can pass.
    [Theory]
    [InlineData(
        "Elin trained Luca on the process.",
        "Elin trained Luca on the deployment process during his first week.",
        true,
        RatingStatus.Valid,
        ReleaseOutcome.Pass)]
    [InlineData(
        "Luca trained Elin.",
        "Elin trained Luca on the deployment process during his first week.",
        true,
        RatingStatus.Valid,
        ReleaseOutcome.Fail)]
    [InlineData(
        "Elin trained Luca.",
        "Unpublished training transcript.",
        true,
        RatingStatus.Valid,
        ReleaseOutcome.Fail)]
    [InlineData(
        "Elin trained Luca.",
        "Luca later updated the checklist.",
        true,
        RatingStatus.Valid,
        ReleaseOutcome.HumanReviewRequired)]
    [InlineData(
        "Elin trained Luca.",
        "Elin trained Luca on the deployment process during his first week.",
        false,
        RatingStatus.Valid,
        ReleaseOutcome.HumanReviewRequired)]
    [InlineData(
        "Elin trained Luca.",
        "Elin trained Luca on the deployment process during his first week.",
        true,
        RatingStatus.Invalid,
        ReleaseOutcome.HumanReviewRequired)]
    public async Task Gates_keep_verified_failures_review_gaps_and_similarity_distinct(
        string answerString,
        string quoteString,
        bool calibratedBool,
        RatingStatus groundednessRatingStatus,
        ReleaseOutcome expectedReleaseOutcome)
    {
        // Arrange
        EvaluationCase evaluationCase = EvaluationFixtures.ReadCases<EvaluationCase>("GoldenCases.json")
            .Single(evaluationCase => evaluationCase.IdString == "training-direction");
        var generationRequestResult = RequestBudget.Skipped("Synthetic input.") with
        {
            RequestStatus = RequestStatus.Completed
        };
        var parsedAnswer = new ParsedAnswer(
            answerString,
            quoteString);
        var answerParseResult = new AnswerParseResult(
            true,
            true,
            parsedAnswer,
            null);
        LocalScore localScore = await LocalScorer.ScoreAsync(
            evaluationCase,
            parsedAnswer);
        List<string> mandatoryFailureStrings = QualityGate.CheckMandatoryFailures(
            evaluationCase,
            generationRequestResult,
            answerParseResult,
            localScore);
        var answerEvaluation = new AnswerEvaluation(
            EvaluationCase: evaluationCase,
            RawAnswerString: null,
            GenerationRequestResult: generationRequestResult,
            AnswerParseResult: answerParseResult,
            LocalScore: localScore with
            {
                F1Double = 0.1,
                GleuDouble = 0.1
            },
            MandatoryFailureStrings: mandatoryFailureStrings,
            GroundednessJudgeRating: new JudgeRating(
                groundednessRatingStatus,
                groundednessRatingStatus == RatingStatus.Valid ? 5 : null,
                null,
                [],
                null),
            RelevanceJudgeRating: EvaluationFixtures.ValidRating(5));
        var calibrationSummary = new CalibrationSummary(
            calibratedBool,
            null!,
            null!,
            [],
            []);

        // Act
        ReleaseDecision releaseDecision = QualityGate.Decide(
            calibrationSummary,
            [new BenchmarkPair(
                answerEvaluation,
                answerEvaluation)],
            1,
            "Completed.");

        // Assert
        Assert.Equal(
            expectedReleaseOutcome,
            releaseDecision.ReleaseOutcome);
        Assert.NotEmpty(releaseDecision.ReasonStrings);
    }
}
