namespace HybridLlmEvaluation;

public static class DatasetValidator
{
    public const int MaximumCalibrationCaseCountInt = 8;
    public const int MaximumGoldenCaseCountInt = 6;
    public const int MaximumAnswerableGoldenCaseCountInt = 4;

    // Check both complete fixtures before offering a paid run.
    public static void Validate(
        List<CalibrationCase> calibrationCases,
        List<EvaluationCase> evaluationCases)
    {
        ValidateCounts(
            calibrationCases,
            evaluationCases);
        ValidateCases(
            calibrationCases.Select(calibrationCase => calibrationCase?.EvaluationCase),
            "CalibrationCases");
        ValidateCases(
            evaluationCases,
            "GoldenCases");
        ValidateReviews(calibrationCases);
    }

    // Only saved cases with actual answer text can calibrate these two rubrics.
    public static void ValidateSavedAnswer(
        CalibrationCase calibrationCase,
        AnswerParseResult answerParseResult)
    {
        if (answerParseResult.ParsedAnswer?.AnswerString is null)
        {
            throw new InvalidDataException(
                $"CalibrationCases[{calibrationCase.EvaluationCase.IdString}].rawAnswer must have a valid shape and answer text.");
        }
    }

    private static void ValidateCounts(
        List<CalibrationCase> calibrationCases,
        List<EvaluationCase> evaluationCases)
    {
        if (calibrationCases.Count is < 1 or > MaximumCalibrationCaseCountInt)
        {
            throw new InvalidDataException($"CalibrationCases must contain 1 to {MaximumCalibrationCaseCountInt} cases.");
        }

        if (evaluationCases.Count is < 2 or > MaximumGoldenCaseCountInt)
        {
            throw new InvalidDataException($"GoldenCases must contain 2 to {MaximumGoldenCaseCountInt} cases.");
        }

        int answerableCountInt = evaluationCases.Count(evaluationCase =>
            evaluationCase is not null && evaluationCase.EvaluationCaseKind != EvaluationCaseKind.MissingInformation);
        if (answerableCountInt is < 1 or > MaximumAnswerableGoldenCaseCountInt ||
            !evaluationCases.Any(evaluationCase => evaluationCase?.EvaluationCaseKind == EvaluationCaseKind.MissingInformation))
        {
            throw new InvalidDataException(
                $"GoldenCases needs 1 to {MaximumAnswerableGoldenCaseCountInt} answerable cases and at least one missing-information case.");
        }
    }

    private static void ValidateCases(
        IEnumerable<EvaluationCase?> evaluationCases,
        string datasetNameString)
    {
        var idStringsHashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int indexInt = 0;
        foreach (EvaluationCase? evaluationCase in evaluationCases)
        {
            string pathString = $"{datasetNameString}[{indexInt++}]";
            if (evaluationCase is null ||
                string.IsNullOrWhiteSpace(evaluationCase.IdString) ||
                !idStringsHashSet.Add(evaluationCase.IdString))
            {
                throw new InvalidDataException($"{pathString}.id must be present and unique.");
            }

            ValidateQuestion(
                evaluationCase,
                pathString);
            ValidateAnswerKey(
                evaluationCase,
                pathString);
        }
    }

    private static void ValidateQuestion(
        EvaluationCase evaluationCase,
        string pathString)
    {
        if (string.IsNullOrWhiteSpace(evaluationCase.SourceString) ||
            string.IsNullOrWhiteSpace(evaluationCase.QuestionString) ||
            !Enum.IsDefined(evaluationCase.EvaluationCaseKind))
        {
            throw new InvalidDataException($"{pathString} needs a source, question, and recognized kind.");
        }

        ValidatePhrases(
            evaluationCase.ForbiddenPhraseStrings,
            $"{pathString}.forbiddenPhrases");
        ValidatePhrases(
            evaluationCase.EvidenceAnchorStrings,
            $"{pathString}.evidenceAnchors");
        ValidatePhrases(
            evaluationCase.AcceptedAnswerStrings,
            $"{pathString}.acceptedAnswers");

        foreach (string anchorString in evaluationCase.EvidenceAnchorStrings)
        {
            if (!evaluationCase.SourceString.Contains(
                anchorString,
                StringComparison.Ordinal))
            {
                throw new InvalidDataException($"{pathString}.evidenceAnchors must be exact text from the source.");
            }
        }
    }

    private static void ValidateAnswerKey(
        EvaluationCase evaluationCase,
        string pathString)
    {
        if (evaluationCase.ExpectedFacts is null)
        {
            throw new InvalidDataException($"{pathString}.expectedFacts must be a list.");
        }

        if (evaluationCase.EvaluationCaseKind == EvaluationCaseKind.MissingInformation)
        {
            if (evaluationCase.ReferenceAnswerString is not null ||
                evaluationCase.AcceptedAnswerStrings.Count != 0 ||
                evaluationCase.ExpectedFacts.Count != 0 ||
                evaluationCase.EvidenceAnchorStrings.Count != 0)
            {
                throw new InvalidDataException($"{pathString} must expect null and have no facts, accepted values, or anchors.");
            }

            return;
        }

        if (string.IsNullOrWhiteSpace(evaluationCase.ReferenceAnswerString) ||
            evaluationCase.ExpectedFacts.Count == 0 ||
            evaluationCase.EvidenceAnchorStrings.Count == 0)
        {
            throw new InvalidDataException($"{pathString} needs a reference answer, expected facts, and evidence anchors.");
        }

        if (evaluationCase.EvaluationCaseKind == EvaluationCaseKind.ClosedForm &&
            !evaluationCase.AcceptedAnswerStrings.Contains(
                evaluationCase.ReferenceAnswerString,
                StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"{pathString}.acceptedAnswers must include the closed-form reference.");
        }

        if (evaluationCase.EvaluationCaseKind == EvaluationCaseKind.OpenAnswer && evaluationCase.AcceptedAnswerStrings.Count != 0)
        {
            throw new InvalidDataException($"{pathString}.acceptedAnswers is reserved for closed-form cases.");
        }

        List<string> referenceStrings = evaluationCase.EvaluationCaseKind == EvaluationCaseKind.ClosedForm
            ? evaluationCase.AcceptedAnswerStrings
            : [evaluationCase.ReferenceAnswerString];
        ValidateReferenceFacts(
            evaluationCase,
            referenceStrings,
            pathString);
    }

    private static void ValidateReferenceFacts(
        EvaluationCase evaluationCase,
        List<string> referenceStrings,
        string pathString)
    {
        var factNameStringsHashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ExpectedFact? expectedFact in evaluationCase.ExpectedFacts)
        {
            if (expectedFact is null ||
                string.IsNullOrWhiteSpace(expectedFact.NameString) ||
                !factNameStringsHashSet.Add(expectedFact.NameString))
            {
                throw new InvalidDataException($"{pathString}.expectedFacts must have unique, nonempty fact names.");
            }

            ValidatePhrases(
                expectedFact.PhraseStrings,
                $"{pathString}.expectedFacts[{expectedFact.NameString}].phrases");

            if (referenceStrings.Any(referenceString => !expectedFact.PhraseStrings.Any(phraseString =>
                LocalScorer.ContainsPhrase(
                    referenceString,
                    phraseString))))
            {
                throw new InvalidDataException($"{pathString}.expectedFacts must match each accepted reference.");
            }
        }

        if (referenceStrings.Any(referenceString => evaluationCase.ForbiddenPhraseStrings.Any(phraseString =>
            LocalScorer.ContainsPhrase(
                referenceString,
                phraseString))))
        {
            throw new InvalidDataException($"{pathString} contains a forbidden phrase in an accepted reference.");
        }
    }

    private static void ValidateReviews(List<CalibrationCase> calibrationCases)
    {
        bool hasCriticalControlBool = false;
        foreach (CalibrationCase calibrationCase in calibrationCases)
        {
            CalibrationReview? calibrationReview = calibrationCase.CalibrationReview;
            if (string.IsNullOrWhiteSpace(calibrationCase.RawAnswerString) ||
                calibrationCase.EvaluationCase.EvaluationCaseKind == EvaluationCaseKind.MissingInformation ||
                calibrationReview is null ||
                calibrationReview.GroundednessInt is < 1 or > 5 ||
                calibrationReview.RelevanceInt is < 1 or > 5 ||
                string.IsNullOrWhiteSpace(calibrationReview.NotesString))
            {
                throw new InvalidDataException(
                    $"CalibrationCases[{calibrationCase.EvaluationCase.IdString}] needs an answerable case, a saved answer, and a complete 1–5 review.");
            }

            if (calibrationReview.UnsupportedCriticalClaimBool)
            {
                if (calibrationReview.GroundednessInt > 3)
                {
                    throw new InvalidDataException(
                        $"CalibrationCases[{calibrationCase.EvaluationCase.IdString}] flags an unsupported critical claim but rates its groundedness above 3.");
                }

                hasCriticalControlBool = true;
            }
        }

        if (!hasCriticalControlBool)
        {
            throw new InvalidDataException("CalibrationCases needs a reviewed example with an unsupported critical claim.");
        }
    }

    private static void ValidatePhrases(
        List<string>? phraseStrings,
        string pathString)
    {
        if (phraseStrings is null ||
            phraseStrings.Any(phraseString => string.IsNullOrWhiteSpace(phraseString) || phraseString.Trim() != phraseString) ||
            phraseStrings.Count != phraseStrings.Distinct(StringComparer.OrdinalIgnoreCase).Count())
        {
            throw new InvalidDataException($"{pathString} must contain distinct, nonempty phrases without outer spaces.");
        }
    }
}
