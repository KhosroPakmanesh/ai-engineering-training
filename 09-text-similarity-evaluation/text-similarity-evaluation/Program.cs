using System.Text.Json;
using TextSimilarityEvaluation;

try
{
    //------------------------------------------------------------------------//
    //                              PREPARATION                               //
    //------------------------------------------------------------------------//

    // 1. Load and validate both examples before scoring their saved answers.
    List<string> fileNameStrings = ["SavedAnswers.json", "WordOrderAnswers.json"];
    var similarityInputs = new List<SimilarityInput>();
    foreach (string fileNameString in fileNameStrings)
    {
        string inputPathString = Path.Combine(
            AppContext.BaseDirectory,
            "SampleData",
            fileNameString);
        string inputJsonString = await File.ReadAllTextAsync(inputPathString);
        SimilarityInput similarityInput = JsonSerializer.Deserialize<SimilarityInput>(inputJsonString)
            ?? throw new InvalidDataException($"{fileNameString} must contain a similarity comparison.");
        SimilarityInputValidator.Validate(similarityInput);
        similarityInputs.Add(similarityInput);
    }

    // 2. Introduce the review task and the local request budget.
    OutputPrinter.PrintIntroduction();

    //------------------------------------------------------------------------//
    //                          SCORING AND RESULTS                           //
    //------------------------------------------------------------------------//

    // 1. Hold the question, source, and reference fixed within each example.
    foreach (SimilarityInput similarityInput in similarityInputs)
    {
        OutputPrinter.PrintQuestion(similarityInput);

        // 2. Calculate F1 and GLEU, then check the claim against the known fact.
        var similarityResults = new List<SimilarityResult>();
        foreach (SavedAnswer savedAnswer in similarityInput.SavedAnswers)
        {
            SimilarityScores similarityScores = await TextSimilarityScorer.ScoreAsync(
                similarityInput.ReferenceString,
                savedAnswer.AnswerString);
            bool factPassedBool = AnswerFactChecker.Check(
                similarityInput,
                savedAnswer.AnswerString);
            similarityResults.Add(new SimilarityResult(
                savedAnswer,
                similarityScores,
                factPassedBool));
        }

        // 3. Use GLEU to break F1 ties so order changes appear earlier in the review queue.
        List<SimilarityResult> orderedSimilarityResults = similarityResults
            .OrderBy(similarityResult => similarityResult.SimilarityScores.F1Double)
            .ThenBy(similarityResult => similarityResult.SimilarityScores.GleuDouble)
            .ToList();
        OutputPrinter.PrintResults(orderedSimilarityResults);
    }

    //------------------------------------------------------------------------//
    //                                 TAKEAWAY                               //
    //------------------------------------------------------------------------//

    // 1. Connect the scores to the review decision and suggest an answer to change.
    OutputPrinter.PrintTakeaway();
    return 0;
}
catch (Exception errorException)
{
    Console.Error.WriteLine(errorException.Message);
    return 1;
}
