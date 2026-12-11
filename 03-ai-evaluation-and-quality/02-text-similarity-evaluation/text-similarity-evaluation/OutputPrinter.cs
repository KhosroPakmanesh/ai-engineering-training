namespace TextSimilarityEvaluation;

public static class OutputPrinter
{
    // Introduce the review task and the local request budget.
    public static void PrintIntroduction()
    {
        ConsoleOutput.PrintHeading("Text similarity evaluation");
        Console.WriteLine("Which replies should you review after a prompt change?");
        ConsoleOutput.PrintColoredLine("Local F1 and GLEU evaluators | 0 model calls | 0 HTTP attempts", ConsoleColor.Gray);
    }

    // Show the source and reference that stay fixed for the next group of answers.
    public static void PrintQuestion(SimilarityInput similarityInput)
    {
        ConsoleOutput.PrintHeading("Question and reference");
        ConsoleOutput.PrintColoredLine($"QUESTION | {similarityInput.QuestionString}", ConsoleColor.Cyan);
        Console.WriteLine($"SOURCE | {similarityInput.SourceString}");
        Console.WriteLine($"REFERENCE | {similarityInput.ReferenceString}");
    }

    // Show what a review queue sorted by F1 and then GLEU would surface first.
    public static void PrintResults(List<SimilarityResult> similarityResults)
    {
        ConsoleOutput.PrintHeading("Review order by lowest F1, then lowest GLEU");
        int indexInt = 0;
        foreach (SimilarityResult similarityResult in similarityResults)
        {
            ConsoleOutput.PrintColoredLine(
                $"[{++indexInt}] {similarityResult.SavedAnswer.IdString}",
                ConsoleColor.White);
            Console.WriteLine($"ANSWER | {similarityResult.SavedAnswer.AnswerString}");
            ConsoleOutput.PrintColoredLine(
                $"F1 {similarityResult.SimilarityScores.F1Double:F2} | " +
                $"GLEU {similarityResult.SimilarityScores.GleuDouble:F2} | " +
                $"FACT {(similarityResult.FactPassedBool ? "PASS" : "FAIL")}",
                similarityResult.FactPassedBool ? ConsoleColor.Gray : ConsoleColor.DarkYellow);
        }
    }

    public static void PrintTakeaway()
    {
        ConsoleOutput.PrintHeading("Try another wording change");
        Console.WriteLine("F1 rewards shared words. GLEU also rewards shared word sequences.");
        Console.WriteLine("Compare the F1 tie with the GLEU ranking, then read the source to see who trained whom.");
        Console.WriteLine("Rewrite an answer in SampleData/WordOrderAnswers.json and compare both scores and the fact check.");
    }
}
