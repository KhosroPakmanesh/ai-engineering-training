namespace LlmBenchmarking;

public static class OutputPrinter
{
    // Make the release decision and the cost of running the comparison visible.
    public static void PrintIntroduction(
        ProviderSettings baselineProviderSettings,
        ProviderSettings candidateProviderSettings,
        int caseCountInt)
    {
        ConsoleOutput.PrintHeading("LLM benchmarking");
        Console.WriteLine($"Can the candidate replace the current model? Both answer the same {caseCountInt} fictional resume questions.");
        int modelCallCountInt = caseCountInt * 2;
        ConsoleOutput.PrintColoredLine(
            $"{baselineProviderSettings.NameString} | {baselineProviderSettings.ModelString} vs {candidateProviderSettings.ModelString}",
            ConsoleColor.Gray);
        ConsoleOutput.PrintColoredLine(
            $"{modelCallCountInt} model calls. Up to {modelCallCountInt * (AiClientFactory.MaxRetries + 1)} HTTP attempts " +
            $"with {AiClientFactory.MaxRetries} retries per call. Cost N/A.",
            ConsoleColor.Gray);
    }

    public static void PrintConfirmation()
    {
        Console.Write("The selected provider receives the fictional questions and resumes. Type RUN to proceed: ");
    }

    public static void PrintDeclined()
    {
        Console.WriteLine("Benchmark skipped. No requests made.");
    }

    public static void PrintModelProgress(ProviderSettings providerSettings)
    {
        ConsoleOutput.PrintColoredLine($"Running {providerSettings.ModelString}…", ConsoleColor.Gray);
    }

    // Show the summary and the cases behind it. Details and raw answers are in the report.
    public static void PrintResults(
        BenchmarkReport benchmarkReport,
        string reportPathString)
    {
        ConsoleOutput.PrintHeading("Model comparison");
        Console.WriteLine("CASES | JSON | SHAPE | FACT RECALL | FORBIDDEN | EXACT | EVIDENCE | ERRORS | P50 | P95 | MODEL");
        foreach (ModelResult modelResult in benchmarkReport.ModelResults)
        {
            ModelSummary modelSummary = modelResult.ModelSummary;
            Console.WriteLine($"{modelSummary.AttemptCountInt} | {Rate(modelSummary.JsonValidRateDouble)} | " +
                $"{Rate(modelSummary.ShapeValidRateDouble)} | {Rate(modelSummary.FactRecallDouble)} | " +
                $"{Rate(modelSummary.ForbiddenFactRateDouble)} | {Rate(modelSummary.ExactMatchRateDouble)} | " +
                $"{Rate(modelSummary.EvidencePassRateDouble)} | {Rate(modelSummary.ErrorRateDouble)} | " +
                $"{Milliseconds(modelSummary.P50MillisecondsDouble)} | {Milliseconds(modelSummary.P95MillisecondsDouble)} | " +
                modelResult.ModelString);
        }

        foreach (ModelResult modelResult in benchmarkReport.ModelResults)
        {
            ConsoleOutput.PrintHeading(modelResult.ModelString);
            int indexInt = 0;
            foreach (CaseResult caseResult in modelResult.CaseResults)
            {
                ConsoleOutput.PrintColoredLine(
                    $"[{++indexInt}] {caseResult.CaseIdString} | {caseResult.QuestionString}",
                    ConsoleColor.Cyan);
                if (caseResult.ErrorString is not null)
                {
                    ConsoleOutput.PrintColoredLine($"ERROR | {caseResult.ErrorString}", ConsoleColor.DarkYellow);
                    continue;
                }

                CaseScore caseScore = caseResult.CaseScore!;
                Console.WriteLine($"JSON {Status(caseScore.JsonValidBool)} | SHAPE {Status(caseScore.ShapeValidBool)} | " +
                    $"FACTS {caseScore.MatchedFactCountInt}/{caseResult.ExpectedFactCountInt} | " +
                    $"FORBIDDEN CLAIM {caseScore.ForbiddenFactFoundBool?.ToString() ?? "N/A"} | " +
                    $"EXACT {Status(caseScore.ExactMatchBool)} | EVIDENCE {Status(caseScore.EvidencePassedBool)}");
            }
        }

        ConsoleOutput.PrintColoredLine($"Saved {reportPathString}", ConsoleColor.Gray);
    }

    public static void PrintTakeaway()
    {
        ConsoleOutput.PrintHeading("Try the next release check");
        Console.WriteLine("Inspect a case where the models disagree. Read the quote to see whether it supports the claim.");
        Console.WriteLine("Change the case count to 1 and run twice to compare how each model answers the same question.");
    }

    private static string Rate(double? valueDouble)
    {
        return valueDouble?.ToString("P0") ?? "N/A";
    }

    private static string Milliseconds(double? valueDouble)
    {
        return valueDouble is null ? "N/A" : $"{valueDouble:F0} ms";
    }

    private static string Status(bool? valueBool)
    {
        return valueBool switch
        {
            true => "PASS",
            false => "FAIL",
            null => "N/A"
        };
    }
}
