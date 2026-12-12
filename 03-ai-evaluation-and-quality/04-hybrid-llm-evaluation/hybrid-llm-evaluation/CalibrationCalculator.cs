namespace HybridLlmEvaluation;

public static class CalibrationCalculator
{
    public const double MinimumWithinOnePointAgreementDouble = 0.875;
    public const double MaximumMeanAbsoluteErrorDouble = 0.75;
    public const int SeriousGroundednessRatingInt = 4;

    // Check agreement per rubric. Missing ratings still count against availability.
    public static CalibrationSummary Calculate(List<CalibrationObservation> calibrationObservations)
    {
        List<CalibrationDisagreement> calibrationDisagreements = [];
        CalibrationCriterionSummary groundednessCalibrationCriterionSummary = SummarizeCriterion(
            calibrationObservations,
            calibrationDisagreements,
            groundednessBool: true);
        CalibrationCriterionSummary relevanceCalibrationCriterionSummary = SummarizeCriterion(
            calibrationObservations,
            calibrationDisagreements,
            groundednessBool: false);

        List<string> reasonStrings = [];
        CheckThresholds(
            groundednessCalibrationCriterionSummary,
            reasonStrings);
        CheckThresholds(
            relevanceCalibrationCriterionSummary,
            reasonStrings);

        foreach (CalibrationDisagreement calibrationDisagreement in calibrationDisagreements)
        {
            if (calibrationDisagreement.SeriousOverratingBool)
            {
                reasonStrings.Add(
                    $"{calibrationDisagreement.CaseIdString} received a high groundedness rating for an unsupported critical claim.");
            }
        }

        bool passedBool = reasonStrings.Count == 0;
        if (passedBool)
        {
            reasonStrings.Add("Both rubrics met the availability and agreement requirements.");
        }

        return new CalibrationSummary(
            PassedBool: passedBool,
            GroundednessCalibrationCriterionSummary: groundednessCalibrationCriterionSummary,
            RelevanceCalibrationCriterionSummary: relevanceCalibrationCriterionSummary,
            CalibrationDisagreements: calibrationDisagreements,
            ReasonStrings: reasonStrings);
    }

    // Only usable rating pairs contribute to agreement and mean error.
    private static CalibrationCriterionSummary SummarizeCriterion(
        List<CalibrationObservation> calibrationObservations,
        List<CalibrationDisagreement> calibrationDisagreements,
        bool groundednessBool)
    {
        string criterionString = groundednessBool ? "Groundedness" : "Relevance";
        int availableCountInt = 0;
        int exactCountInt = 0;
        int withinOnePointCountInt = 0;
        int absoluteErrorTotalInt = 0;
        foreach (CalibrationObservation calibrationObservation in calibrationObservations)
        {
            CalibrationReview calibrationReview = calibrationObservation.CalibrationReview;
            AnswerEvaluation answerEvaluation = calibrationObservation.AnswerEvaluation;
            int humanRatingInt = groundednessBool ? calibrationReview.GroundednessInt : calibrationReview.RelevanceInt;
            JudgeRating judgeRating = groundednessBool
                ? answerEvaluation.GroundednessJudgeRating
                : answerEvaluation.RelevanceJudgeRating;
            int? judgeRatingInt = judgeRating.RatingStatus == RatingStatus.Valid ? judgeRating.RatingInt : null;
            int? differenceInt = judgeRatingInt - humanRatingInt;
            if (differenceInt is int ratingDifferenceInt)
            {
                availableCountInt++;
                int absoluteDifferenceInt = Math.Abs(ratingDifferenceInt);
                absoluteErrorTotalInt += absoluteDifferenceInt;
                if (absoluteDifferenceInt == 0)
                {
                    exactCountInt++;
                }

                if (absoluteDifferenceInt <= 1)
                {
                    withinOnePointCountInt++;
                }
            }

            if (differenceInt != 0)
            {
                bool seriousOverratingBool = groundednessBool && calibrationReview.UnsupportedCriticalClaimBool &&
                    judgeRatingInt >= SeriousGroundednessRatingInt && differenceInt > 0;
                calibrationDisagreements.Add(new CalibrationDisagreement(
                    answerEvaluation.EvaluationCase.IdString,
                    criterionString,
                    humanRatingInt,
                    judgeRatingInt,
                    differenceInt,
                    judgeRating.RatingStatus,
                    seriousOverratingBool));
            }
        }

        return new CalibrationCriterionSummary(
            CriterionString: criterionString,
            ExpectedCountInt: calibrationObservations.Count,
            AvailableCountInt: availableCountInt,
            AvailabilityDouble: Rate(
                availableCountInt,
                calibrationObservations.Count),
            ExactAgreementDouble: Rate(
                exactCountInt,
                availableCountInt),
            WithinOnePointAgreementDouble: Rate(
                withinOnePointCountInt,
                availableCountInt),
            MeanAbsoluteErrorDouble: Rate(
                absoluteErrorTotalInt,
                availableCountInt));
    }

    // Zero observations give no agreement estimate.
    private static double? Rate(
        int numeratorInt,
        int denominatorInt)
    {
        return denominatorInt == 0 ? null : (double)numeratorInt / denominatorInt;
    }

    private static void CheckThresholds(
        CalibrationCriterionSummary calibrationCriterionSummary,
        List<string> reasonStrings)
    {
        string criterionString = calibrationCriterionSummary.CriterionString;
        if (calibrationCriterionSummary.AvailabilityDouble != 1)
        {
            reasonStrings.Add($"{criterionString} needs a valid judge rating for every saved answer.");
        }

        if (calibrationCriterionSummary.WithinOnePointAgreementDouble is null or < MinimumWithinOnePointAgreementDouble)
        {
            reasonStrings.Add($"{criterionString} needs at least {MinimumWithinOnePointAgreementDouble:P1} within one point.");
        }

        if (calibrationCriterionSummary.MeanAbsoluteErrorDouble is null or > MaximumMeanAbsoluteErrorDouble)
        {
            reasonStrings.Add($"{criterionString} needs a mean absolute error of {MaximumMeanAbsoluteErrorDouble:0.00} or less.");
        }
    }
}
