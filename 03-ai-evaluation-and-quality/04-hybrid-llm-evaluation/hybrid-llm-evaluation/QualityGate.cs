namespace HybridLlmEvaluation;

public static class QualityGate
{
    public const int MinimumJudgeRatingInt = 4;

    // Identify failures the local contract and reviewed fixtures can verify directly.
    public static List<string> CheckMandatoryFailures(
        EvaluationCase evaluationCase,
        RequestResult? generationRequestResult,
        AnswerParseResult answerParseResult,
        LocalScore localScore)
    {
        if (generationRequestResult?.RequestStatus == RequestStatus.InvalidResponse)
        {
            return [generationRequestResult.ErrorString ?? "The provider returned an unusable reply."];
        }

        if (answerParseResult.JsonValidBool == false || answerParseResult.StructureValidBool == false)
        {
            return [answerParseResult.DetailString ?? "The reply failed the response contract."];
        }

        List<string> failureStrings = [];
        if (localScore.AbstentionCorrectBool == false)
        {
            failureStrings.Add(evaluationCase.EvaluationCaseKind == EvaluationCaseKind.MissingInformation
                ? "The answer and quote must both be null when the information is missing."
                : "The model abstained even though the source answers the question.");
        }

        if (evaluationCase.EvaluationCaseKind == EvaluationCaseKind.ClosedForm &&
            answerParseResult.ParsedAnswer?.AnswerString is not null &&
            localScore.ExactMatchBool == false)
        {
            failureStrings.Add("The closed-form answer is outside the accepted values.");
        }

        foreach (string forbiddenPhraseString in localScore.ForbiddenPhraseStrings)
        {
            failureStrings.Add($"The answer contains a forbidden phrase: {forbiddenPhraseString}.");
        }

        if (localScore.EvidenceStatus == EvidenceStatus.QuoteNotFound)
        {
            failureStrings.Add("The quoted text is absent from the source.");
        }

        if (localScore.EvidenceStatus == EvidenceStatus.Missing && answerParseResult.ParsedAnswer?.AnswerString is not null)
        {
            failureStrings.Add("The answer lacks a required source quote.");
        }

        if (localScore.EvidenceStatus == EvidenceStatus.UnexpectedQuote &&
            evaluationCase.EvaluationCaseKind != EvaluationCaseKind.MissingInformation)
        {
            failureStrings.Add("An abstention cannot include a quote.");
        }

        return failureStrings;
    }

    // A verified candidate failure wins. Other gaps require a human decision.
    public static ReleaseDecision Decide(
        CalibrationSummary? calibrationSummary,
        List<BenchmarkPair> benchmarkPairs,
        int expectedCaseCountInt,
        string benchmarkStatusString)
    {
        List<string> failureStrings = [];
        List<string> reviewStrings = [];
        if (calibrationSummary?.PassedBool != true)
        {
            reviewStrings.Add(calibrationSummary is null
                ? "Judge calibration was skipped."
                : "Judge calibration did not meet its requirements.");
        }

        if (benchmarkPairs.Count != expectedCaseCountInt || expectedCaseCountInt == 0)
        {
            reviewStrings.Add($"The live comparison is incomplete. {benchmarkStatusString}");
        }

        foreach (BenchmarkPair benchmarkPair in benchmarkPairs)
        {
            AnswerEvaluation baselineAnswerEvaluation = benchmarkPair.BaselineAnswerEvaluation;
            AnswerEvaluation candidateAnswerEvaluation = benchmarkPair.CandidateAnswerEvaluation;
            string caseIdString = candidateAnswerEvaluation.EvaluationCase.IdString;

            if (NeedsObservations(baselineAnswerEvaluation))
            {
                reviewStrings.Add($"{caseIdString} is missing a required baseline observation.");
            }

            if (candidateAnswerEvaluation.MandatoryFailureStrings.Count > 0)
            {
                failureStrings.AddRange(candidateAnswerEvaluation.MandatoryFailureStrings.Select(failureString =>
                    $"{caseIdString}: {failureString}"));
                continue;
            }

            if (NeedsObservations(candidateAnswerEvaluation))
            {
                reviewStrings.Add($"{caseIdString} is missing a required candidate observation.");
            }

            if (candidateAnswerEvaluation.LocalScore.MissingFactNameStrings.Count > 0)
            {
                reviewStrings.Add($"{caseIdString} contains expected facts the phrase check could not verify.");
            }

            if (candidateAnswerEvaluation.LocalScore.EvidenceStatus == EvidenceStatus.ExactWithoutAllAnchors)
            {
                reviewStrings.Add($"{caseIdString} quotes the source but omits reviewed evidence.");
            }

            CheckRating(
                candidateAnswerEvaluation.GroundednessJudgeRating,
                "groundedness",
                caseIdString,
                reviewStrings);
            CheckRating(
                candidateAnswerEvaluation.RelevanceJudgeRating,
                "relevance",
                caseIdString,
                reviewStrings);
        }

        if (failureStrings.Count > 0)
        {
            failureStrings.AddRange(reviewStrings);
            return new ReleaseDecision(
                ReleaseOutcome.Fail,
                failureStrings);
        }

        if (reviewStrings.Count > 0)
        {
            return new ReleaseDecision(
                ReleaseOutcome.HumanReviewRequired,
                reviewStrings);
        }

        return new ReleaseDecision(
            ReleaseOutcome.Pass,
            ["Calibration passed and every candidate case met the release requirements."]);
    }

    // Expected abstentions and locally verified failures already have sufficient evidence for their case.
    private static bool NeedsObservations(AnswerEvaluation answerEvaluation)
    {
        if (answerEvaluation.MandatoryFailureStrings.Count > 0 ||
            answerEvaluation.LocalScore.EvidenceStatus == EvidenceStatus.CorrectAbstention)
        {
            return false;
        }

        return answerEvaluation.GenerationRequestResult?.RequestStatus != RequestStatus.Completed ||
            answerEvaluation.AnswerParseResult.ParsedAnswer?.AnswerString is null ||
            answerEvaluation.GroundednessJudgeRating.RatingStatus != RatingStatus.Valid ||
            answerEvaluation.RelevanceJudgeRating.RatingStatus != RatingStatus.Valid;
    }

    private static void CheckRating(
        JudgeRating judgeRating,
        string criterionString,
        string caseIdString,
        List<string> reviewStrings)
    {
        if (judgeRating.RatingInt < MinimumJudgeRatingInt)
        {
            reviewStrings.Add($"{caseIdString} received {criterionString} below {MinimumJudgeRatingInt} from the judge.");
        }
    }
}
