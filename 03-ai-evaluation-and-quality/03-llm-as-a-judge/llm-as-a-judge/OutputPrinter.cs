namespace LlmAsAJudge;

public static class OutputPrinter
{
    // Show what is being calibrated and which inputs go to the model API.
    public static void PrintIntroduction(
        ProviderSettings providerSettings,
        int caseCountInt)
    {
        ConsoleOutput.PrintHeading("LLM-as-a-judge");
        Console.WriteLine("Would you trust a judge to compare answers after a retrieval change?");
        int judgeCallCountInt = caseCountInt * 2;
        ConsoleOutput.PrintColoredLine(
            $"Judge {providerSettings} | {caseCountInt} saved answers | {judgeCallCountInt} judge calls",
            ConsoleColor.Gray);
        ConsoleOutput.PrintColoredLine(
            $"Up to {judgeCallCountInt * (AiClientFactory.MaxRetries + 1)} HTTP attempts " +
            $"with {AiClientFactory.MaxRetries} retries per call. Cost N/A.",
            ConsoleColor.Gray);
    }

    public static void PrintConfirmation()
    {
        Console.Write("The provider receives the fictional question, source, and answer text across the checks. Type RUN to proceed: ");
    }

    public static void PrintDeclined()
    {
        Console.WriteLine("Judging skipped. No requests made.");
    }

    public static void PrintProgress(JudgeCase judgeCase)
    {
        ConsoleOutput.PrintColoredLine($"Judging {judgeCase.IdString}…", ConsoleColor.Gray);
    }

    // Report criteria and disagreements separately so an average cannot hide them.
    public static void PrintResults(
        List<JudgeCaseResult> judgeCaseResults,
        string reportPathString)
    {
        ConsoleOutput.PrintHeading("Judge and human ratings");
        int indexInt = 0;
        foreach (JudgeCaseResult judgeCaseResult in judgeCaseResults)
        {
            JudgeCase judgeCase = judgeCaseResult.JudgeCase;
            ConsoleOutput.PrintColoredLine($"[{++indexInt}] {judgeCase.IdString} | {judgeCase.QuestionString}", ConsoleColor.Cyan);
            Console.WriteLine($"SOURCE | {judgeCase.SourceString}");
            Console.WriteLine($"ANSWER | {judgeCase.AnswerString}");
            Console.WriteLine($"HUMAN NOTES | {judgeCase.HumanNotesString}");
            PrintCriterion(judgeCaseResult.GroundednessCriterionResult);
            PrintCriterion(judgeCaseResult.RelevanceCriterionResult);
        }

        PrintAgreement(judgeCaseResults.Select(judgeCaseResult => judgeCaseResult.GroundednessCriterionResult).ToList());
        PrintAgreement(judgeCaseResults.Select(judgeCaseResult => judgeCaseResult.RelevanceCriterionResult).ToList());
        ConsoleOutput.PrintColoredLine($"Saved {reportPathString}", ConsoleColor.Gray);
    }

    public static void PrintTakeaway()
    {
        ConsoleOutput.PrintHeading("Review a disagreement");
        Console.WriteLine("Read the saved evidence and compare the human notes with the judge's explanation.");
        Console.WriteLine("Rewrite one saved answer and rate it yourself before sending it to the judge again.");
    }

    private static void PrintCriterion(CriterionResult criterionResult)
    {
        string statusString = criterionResult.ErrorString is not null
            ? $"ERROR | {criterionResult.ErrorString}"
            : criterionResult.JudgeRatingInt == criterionResult.HumanRatingInt ? "AGREES" : "DIFFERS";
        ConsoleOutput.PrintColoredLine(
            $"{criterionResult.CriterionString.ToUpperInvariant()} | HUMAN {criterionResult.HumanRatingInt}/5 | " +
            $"JUDGE {criterionResult.JudgeRatingInt?.ToString() ?? "N/A"}/5 | {statusString}",
            criterionResult.JudgeRatingInt == criterionResult.HumanRatingInt ? ConsoleColor.Gray : ConsoleColor.DarkYellow);
        if (!string.IsNullOrWhiteSpace(criterionResult.ReasonString))
        {
            Console.WriteLine($"JUDGE REASON | {criterionResult.ReasonString}");
        }
    }

    private static void PrintAgreement(List<CriterionResult> criterionResults)
    {
        int usableCountInt = criterionResults.Count(criterionResult => criterionResult.JudgeRatingInt.HasValue);
        int agreementCountInt = criterionResults.Count(criterionResult =>
            criterionResult.JudgeRatingInt == criterionResult.HumanRatingInt);
        string agreementString = usableCountInt == 0 ? "N/A" : $"{agreementCountInt}/{usableCountInt}";
        Console.WriteLine($"{criterionResults[0].CriterionString} exact agreement {agreementString} | " +
            $"Unavailable ratings {criterionResults.Count - usableCountInt}");
    }
}
