using System.Text.Encodings.Web;
using System.Text.Json;

namespace HybridLlmEvaluation;

public static class OutputPrinter
{
    private const int TextWidthInt = 100;
    private const int DividerWidthInt = 42;
    private const int CaseLabelWidthInt = 9;
    private const int ModelLabelWidthInt = 9;
    private const int RubricLabelWidthInt = 12;

    private static readonly JsonSerializerOptions _displayJsonSerializerOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    // Introduce each stage before asking the learner to choose the scope.
    public static void PrintIntroduction(
        int savedAnswerCountInt,
        int benchmarkQuestionCountInt)
    {
        ConsoleOutput.PrintHeading("Hybrid LLM Evaluation");
        PrintText($"Calibrate a judge on {savedAnswerCountInt} reviewed fictional résumé answers.");
        PrintText($"The optional benchmark compares two models on the same {benchmarkQuestionCountInt} questions.");
        PrintText("Only the answer model changes. The sources, instructions, generation settings, and schema stay fixed.");
        PrintText("Watch for high-overlap contradictions and correct paraphrases.");
        Console.WriteLine();
        PrintText("Type CALIBRATE for saved answers only, BENCHMARK to also plan a live comparison, or Enter to skip.");
    }

    public static void PrintCalibrationPlan(
        RunModels runModels,
        List<RequestTotals> requestTotals)
    {
        ConsoleOutput.PrintHeading("\nCalibration request plan");
        PrintField(
            "PROVIDER",
            runModels.ProviderString,
            ConsoleColor.Gray,
            ModelLabelWidthInt);
        PrintField(
            "JUDGE",
            runModels.JudgeModelString,
            ConsoleColor.Gray,
            ModelLabelWidthInt);
        Console.WriteLine();
        PrintBudget(
            requestTotals,
            RequestStage.Calibration);
        PrintText($"Each judge reply allows {JudgeRequest.MaxOutputTokensInt} output tokens.");
        PrintText(
            $"Each call has a {AiClientFactory.RequestTimeoutSeconds}-second deadline and up to {AiClientFactory.MaxRetries} HTTP retries.");
        Console.WriteLine();
        PrintText("Type RUN to send the fictional source, question, and saved answer to the evaluators as needed.");
    }

    public static void PrintCalibrationProgress()
    {
        ConsoleOutput.PrintHeading("\nCalibrating the judge");
        Console.WriteLine("Checking source support and relevance on the reviewed answers.");
    }

    // Show disagreements before the learner decides whether to spend more calls.
    public static void PrintCalibrationResults(
        List<CalibrationObservation> calibrationObservations,
        CalibrationSummary? calibrationSummary)
    {
        ConsoleOutput.PrintHeading("\nJudge calibration");
        if (calibrationSummary is null)
        {
            PrintField(
                "CALIBRATION",
                "Skipped. No judge ratings were requested.");
        }
        else
        {
            PrintField(
                "CALIBRATION",
                calibrationSummary.PassedBool ? "Pass" : "Fail",
                calibrationSummary.PassedBool ? ConsoleColor.Cyan : ConsoleColor.DarkYellow);
            Console.WriteLine();
            PrintAgreement(calibrationSummary.GroundednessCalibrationCriterionSummary);
            PrintAgreement(calibrationSummary.RelevanceCalibrationCriterionSummary);
            foreach (string reasonString in calibrationSummary.ReasonStrings)
            {
                PrintText(
                    reasonString,
                    prefixString: "  ");
            }
        }

        ConsoleOutput.PrintHeading("\nSaved answers");
        for (int caseIndexInt = 0; caseIndexInt < calibrationObservations.Count; caseIndexInt++)
        {
            CalibrationObservation calibrationObservation = calibrationObservations[caseIndexInt];
            AnswerEvaluation answerEvaluation = calibrationObservation.AnswerEvaluation;
            PrintCase(
                caseIndexInt + 1,
                answerEvaluation.EvaluationCase);
            PrintAnswer(
                1,
                "SAVED ANSWER",
                answerEvaluation);
            Console.WriteLine();
            PrintField(
                "HUMAN RATINGS",
                $"Groundedness {calibrationObservation.CalibrationReview.GroundednessInt}/5, " +
                $"relevance {calibrationObservation.CalibrationReview.RelevanceInt}/5",
                labelWidthInt: 13);
            PrintField(
                "REVIEW NOTE",
                calibrationObservation.CalibrationReview.NotesString,
                labelWidthInt: 13);
        }

        if (calibrationSummary is null || calibrationSummary.CalibrationDisagreements.Count == 0)
        {
            return;
        }

        ConsoleOutput.PrintHeading("\nCalibration disagreements");
        foreach (CalibrationDisagreement calibrationDisagreement in calibrationSummary.CalibrationDisagreements)
        {
            string labelString = calibrationDisagreement.DifferenceInt.HasValue ? "DISAGREEMENT" : "RATING UNAVAILABLE";
            if (calibrationDisagreement.SeriousOverratingBool)
            {
                labelString = "SERIOUS OVERRATING";
            }

            string judgeRatingString = calibrationDisagreement.JudgeRatingInt?.ToString() ??
                RatingLabel(calibrationDisagreement.RatingStatus);
            PrintField(
                labelString,
                $"{calibrationDisagreement.CaseIdString}, {calibrationDisagreement.CriterionString}. " +
                $"Human {calibrationDisagreement.HumanRatingInt}/5, judge {judgeRatingString}.",
                ConsoleColor.DarkYellow,
                labelWidthInt: 18);
        }
    }

    public static void PrintBenchmarkPlan(
        RunModels runModels,
        List<RequestTotals> requestTotals)
    {
        ConsoleOutput.PrintHeading("\nLive benchmark request plan");
        PrintField(
            "BASELINE",
            runModels.BaselineModelString ?? "",
            ConsoleColor.Gray,
            ModelLabelWidthInt);
        PrintField(
            "CANDIDATE",
            runModels.CandidateModelString ?? "",
            ConsoleColor.Gray,
            ModelLabelWidthInt);
        PrintField(
            "JUDGE",
            runModels.JudgeModelString,
            ConsoleColor.Gray,
            ModelLabelWidthInt);
        Console.WriteLine();
        PrintBudget(
            requestTotals,
            RequestStage.Generation);
        PrintBudget(
            requestTotals,
            RequestStage.BenchmarkJudging);
        PrintText(
            $"Generation uses temperature {BenchmarkRequest.TemperatureFloat:F1} and {BenchmarkRequest.MaxOutputTokensInt} output tokens.");
        Console.WriteLine();
        PrintText("Type RUN to send the live benchmark requests. Any other input skips this stage.");
    }

    public static void PrintGenerationProgress(EvaluationCase evaluationCase)
    {
        PrintField(
            "REQUESTING BASELINE AND CANDIDATE",
            evaluationCase.IdString,
            ConsoleColor.Gray);
    }

    public static void PrintBenchmarkJudgingProgress()
    {
        ConsoleOutput.PrintHeading("\nJudging eligible benchmark answers");
        Console.WriteLine("Each eligible answer uses the same two rubrics as calibration.");
    }

    public static void PrintResults(
        EvaluationReport evaluationReport,
        string reportPathString)
    {
        ConsoleOutput.PrintHeading("\nBenchmark results");
        PrintText(evaluationReport.BenchmarkStatusString);
        for (int caseIndexInt = 0; caseIndexInt < evaluationReport.BenchmarkPairs.Count; caseIndexInt++)
        {
            BenchmarkPair benchmarkPair = evaluationReport.BenchmarkPairs[caseIndexInt];
            PrintCase(
                caseIndexInt + 1,
                benchmarkPair.CandidateAnswerEvaluation.EvaluationCase);
            PrintAnswer(
                1,
                $"BASELINE | {evaluationReport.RunModels?.BaselineModelString}",
                benchmarkPair.BaselineAnswerEvaluation);
            PrintAnswer(
                2,
                $"CANDIDATE | {evaluationReport.RunModels?.CandidateModelString}",
                benchmarkPair.CandidateAnswerEvaluation);
        }

        ConsoleOutput.PrintHeading("\nRelease decision");
        string outcomeString = evaluationReport.ReleaseDecision.ReleaseOutcome switch
        {
            ReleaseOutcome.Pass => "Pass",
            ReleaseOutcome.Fail => "Fail",
            _ => "Human review required"
        };
        PrintField(
            "STATUS",
            outcomeString);
        foreach (string reasonString in evaluationReport.ReleaseDecision.ReasonStrings)
        {
            PrintText(
                reasonString,
                prefixString: "  ");
        }

        Console.WriteLine();
        foreach (RequestTotals requestTotals in evaluationReport.RequestTotals)
        {
            PrintField(
                StageLabel(requestTotals.RequestStage),
                $"{requestTotals.ModelCallCountInt}/{requestTotals.ModelCallLimitInt} model calls, " +
                $"{requestTotals.HttpAttemptCountInt}/{requestTotals.HttpAttemptLimitInt} HTTP attempts",
                ConsoleColor.Gray,
                labelWidthInt: 15);
        }

        Console.WriteLine();
        PrintField(
            "REPORT",
            reportPathString,
            ConsoleColor.Gray);
    }

    public static void PrintTakeaway()
    {
        ConsoleOutput.PrintHeading("\nTakeaway");
        PrintText("Text overlap helps find changed answers. Read the facts, the quote, and the judge's explanation together.");
        PrintText("The saved answers show how calibration works on a small sample. Production use needs broader review.");
        PrintText("Try rewriting the certification paraphrase and read both similarity scores and its groundedness rating.");
    }

    private static void PrintCase(
        int caseNumberInt,
        EvaluationCase evaluationCase)
    {
        PrintDivider($"Case {caseNumberInt} · {evaluationCase.IdString}");
        PrintField(
            "QUESTION",
            evaluationCase.QuestionString,
            ConsoleColor.Cyan,
            CaseLabelWidthInt);
        PrintField(
            "SOURCE",
            evaluationCase.SourceString,
            labelWidthInt: CaseLabelWidthInt);
        PrintField(
            "REFERENCE",
            evaluationCase.ReferenceAnswerString ?? "(information absent)",
            labelWidthInt: CaseLabelWidthInt);
    }

    private static void PrintAnswer(
        int answerNumberInt,
        string titleString,
        AnswerEvaluation answerEvaluation)
    {
        PrintDivider($"Answer {answerNumberInt} · {titleString}");
        PrintRawAnswer(answerEvaluation.RawAnswerString);
        Console.WriteLine();
        if (answerEvaluation.GenerationRequestResult is RequestResult requestResult)
        {
            PrintRequest(requestResult);
            Console.WriteLine();
        }

        AnswerParseResult answerParseResult = answerEvaluation.AnswerParseResult;
        LocalScore localScore = answerEvaluation.LocalScore;
        PrintText(
            $"JSON | {CheckLabel(answerParseResult.JsonValidBool)}  ·  SHAPE | {CheckLabel(answerParseResult.StructureValidBool)}  ·  " +
            $"EXACT MATCH | {CheckLabel(localScore.ExactMatchBool)}  ·  ABSTENTION RULE | {CheckLabel(localScore.AbstentionCorrectBool)}",
            ConsoleColor.DarkYellow);
        PrintText(
            $"FACT RECALL | {NumberLabel(localScore.FactRecallDouble, "P0")}  ·  " +
            $"F1 | {NumberLabel(localScore.F1Double)}  ·  GLEU | {NumberLabel(localScore.GleuDouble)}",
            ConsoleColor.DarkYellow);
        PrintField(
            "EVIDENCE",
            EvidenceLabel(localScore.EvidenceStatus),
            ConsoleColor.DarkYellow);
        if (localScore.MissingFactNameStrings.Count > 0)
        {
            PrintField(
                "UNCHECKED FACTS",
                string.Join(", ", localScore.MissingFactNameStrings));
        }

        if (localScore.EvidenceStatus == EvidenceStatus.ExactAndAnchored)
        {
            Console.WriteLine();
            ConsoleOutput.PrintColoredLine(
                "MATCHED SOURCE QUOTE",
                ConsoleColor.Cyan);
            PrintText(
                answerParseResult.ParsedAnswer?.QuoteString ?? "",
                prefixString: "  ");
        }

        foreach (string mandatoryFailureString in answerEvaluation.MandatoryFailureStrings)
        {
            PrintField(
                "LOCAL FAILURE",
                mandatoryFailureString,
                ConsoleColor.DarkYellow);
        }

        PrintJudgment(
            "GROUNDEDNESS",
            answerEvaluation.GroundednessJudgeRating);
        PrintJudgment(
            "RELEVANCE",
            answerEvaluation.RelevanceJudgeRating);
    }

    private static void PrintJudgment(
        string labelString,
        JudgeRating judgeRating)
    {
        Console.WriteLine();
        PrintField(
            labelString,
            judgeRating.RatingInt is int ratingInt ? $"{ratingInt}/5" : RatingLabel(judgeRating.RatingStatus),
            ConsoleColor.DarkYellow,
            RubricLabelWidthInt);
        if (!string.IsNullOrWhiteSpace(judgeRating.ExplanationString))
        {
            PrintText(
                judgeRating.ExplanationString,
                prefixString: "  ");
        }

        foreach (string diagnosticString in judgeRating.DiagnosticStrings)
        {
            PrintText(
                diagnosticString,
                prefixString: "  ");
        }

        if (judgeRating.RequestResult is RequestResult requestResult)
        {
            PrintRequest(
                requestResult,
                prefixString: "  ");
        }
    }

    private static void PrintRequest(
        RequestResult requestResult,
        string prefixString = "")
    {
        string millisecondsString = NumberLabel(
            requestResult.LatencyMillisecondsDouble,
            "0");
        string tokenCountsString = $"{requestResult.InputTokenCountLong?.ToString() ?? "N/A"}/" +
            $"{requestResult.OutputTokenCountLong?.ToString() ?? "N/A"}/{requestResult.TotalTokenCountLong?.ToString() ?? "N/A"}";
        PrintText(
            $"REQUEST | {RequestLabel(requestResult.RequestStatus)}  ·  TIME | {millisecondsString} ms\n" +
            $"TOKENS in/out/total | {tokenCountsString}  ·  HTTP ATTEMPTS | {requestResult.HttpAttemptCountInt}",
            ConsoleColor.Gray,
            prefixString);
        if (requestResult.ErrorString is not null)
        {
            PrintField(
                $"{prefixString}REQUEST DETAIL",
                requestResult.ErrorString,
                ConsoleColor.DarkYellow);
        }
    }

    private static void PrintAgreement(CalibrationCriterionSummary calibrationCriterionSummary)
    {
        PrintField(
            calibrationCriterionSummary.CriterionString.ToUpperInvariant(),
            $"RATINGS | {calibrationCriterionSummary.AvailableCountInt}/{calibrationCriterionSummary.ExpectedCountInt}  ·  " +
            $"EXACT | {NumberLabel(calibrationCriterionSummary.ExactAgreementDouble, "P1")}  ·  " +
            $"WITHIN ONE | {NumberLabel(calibrationCriterionSummary.WithinOnePointAgreementDouble, "P1")}\n" +
            $"MEAN ABSOLUTE ERROR | {NumberLabel(calibrationCriterionSummary.MeanAbsoluteErrorDouble)}",
            ConsoleColor.DarkYellow,
            RubricLabelWidthInt);
    }

    private static void PrintBudget(
        List<RequestTotals> allRequestTotals,
        RequestStage requestStage)
    {
        RequestTotals requestTotals = allRequestTotals.Single(requestTotals => requestTotals.RequestStage == requestStage);
        PrintField(
            StageLabel(requestStage),
            $"Up to {requestTotals.ModelCallLimitInt} model calls and {requestTotals.HttpAttemptLimitInt} HTTP attempts.",
            ConsoleColor.Gray,
            labelWidthInt: 15);
    }

    // Give each case and answer the same numbered divider as the first lesson's summaries.
    private static void PrintDivider(string titleString)
    {
        string headingString = $"── {titleString} ";
        int ruleWidthInt = Math.Max(
            2,
            DividerWidthInt - headingString.Length);
        string ruleString = new(
            '─',
            ruleWidthInt);
        ConsoleOutput.PrintColoredLine(
            $"\n{headingString}{ruleString}",
            ConsoleColor.White);
    }

    // Indent valid JSON for inspection and show malformed responses verbatim.
    private static void PrintRawAnswer(string? rawAnswerString)
    {
        if (rawAnswerString is null)
        {
            Console.WriteLine("(no raw answer)");
            return;
        }

        try
        {
            using JsonDocument answerJsonDocument = JsonDocument.Parse(rawAnswerString);
            Console.WriteLine(JsonSerializer.Serialize(
                answerJsonDocument.RootElement,
                _displayJsonSerializerOptions));
        }
        catch (JsonException)
        {
            Console.WriteLine(rawAnswerString);
        }
    }

    private static void PrintField(
        string labelString,
        string valueString,
        ConsoleColor? consoleColor = null,
        int labelWidthInt = 0)
    {
        PrintText(
            valueString,
            consoleColor,
            $"{labelString.PadRight(labelWidthInt)} | ");
    }

    // Keep words intact and line up continuations beneath the first value.
    private static void PrintText(
        string textString,
        ConsoleColor? consoleColor = null,
        string prefixString = "")
    {
        List<string> lineStrings = [];
        using var textStringReader = new StringReader(textString);
        string linePrefixString = prefixString;
        string continuationPrefixString = new(
            ' ',
            prefixString.Length);
        int availableWidthInt = Math.Max(
            1,
            TextWidthInt - prefixString.Length);
        while (textStringReader.ReadLine() is string lineString)
        {
            while (lineString.Length > availableWidthInt)
            {
                int breakIndexInt = lineString.LastIndexOf(
                    ' ',
                    availableWidthInt);
                if (breakIndexInt <= 0)
                {
                    // A long token, such as a file path, should stay in one piece.
                    breakIndexInt = lineString.IndexOf(
                        ' ',
                        availableWidthInt);
                    if (breakIndexInt < 0)
                    {
                        break;
                    }
                }

                lineStrings.Add(linePrefixString + lineString[..breakIndexInt].TrimEnd());
                lineString = lineString[(breakIndexInt + 1)..].TrimStart(' ');
                linePrefixString = continuationPrefixString;
            }

            lineStrings.Add(lineString.Length == 0 ? "" : linePrefixString + lineString);
            linePrefixString = continuationPrefixString;
        }

        string formattedString = lineStrings.Count == 0
            ? prefixString.TrimEnd()
            : string.Join(
                Environment.NewLine,
                lineStrings);
        if (consoleColor is ConsoleColor selectedConsoleColor)
        {
            ConsoleOutput.PrintColoredLine(
                formattedString,
                selectedConsoleColor);
        }
        else
        {
            Console.WriteLine(formattedString);
        }
    }

    private static string StageLabel(RequestStage requestStage)
    {
        return requestStage switch
        {
            RequestStage.Calibration => "CALIBRATION",
            RequestStage.Generation => "LIVE GENERATION",
            _ => "LIVE JUDGING"
        };
    }

    private static string RequestLabel(RequestStatus requestStatus)
    {
        return requestStatus switch
        {
            RequestStatus.InvalidResponse => "Invalid reply",
            RequestStatus.RequestFailed => "Request failed",
            RequestStatus.TimedOut => "Timed out",
            RequestStatus.Skipped => "Skipped",
            _ => "Completed"
        };
    }

    private static string CheckLabel(bool? checkBool)
    {
        return checkBool switch
        {
            true => "Pass",
            false => "Fail",
            null => "N/A"
        };
    }

    private static string NumberLabel(
        double? valueDouble,
        string formatString = "0.00")
    {
        return valueDouble?.ToString(formatString) ?? "N/A";
    }

    private static string EvidenceLabel(EvidenceStatus evidenceStatus)
    {
        return evidenceStatus switch
        {
            EvidenceStatus.CorrectAbstention => "Correct abstention",
            EvidenceStatus.ExactAndAnchored => "Exact quote with reviewed evidence",
            EvidenceStatus.ExactWithoutAllAnchors => "Exact quote, reviewed evidence missing",
            EvidenceStatus.QuoteNotFound => "Quote absent from source",
            EvidenceStatus.UnexpectedQuote => "Unexpected quote with abstention",
            EvidenceStatus.Missing => "Required quote missing",
            _ => "N/A"
        };
    }

    private static string RatingLabel(RatingStatus ratingStatus)
    {
        return ratingStatus switch
        {
            RatingStatus.Missing => "Missing rating",
            RatingStatus.Invalid => "Invalid rating",
            RatingStatus.Unavailable => "Unavailable",
            RatingStatus.Skipped => "Skipped",
            _ => "Valid"
        };
    }
}
