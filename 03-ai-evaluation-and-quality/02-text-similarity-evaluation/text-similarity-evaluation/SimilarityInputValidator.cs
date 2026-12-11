namespace TextSimilarityEvaluation;

public static class SimilarityInputValidator
{
    // Require a fixed reference, an explicit fact rule, and distinct answer IDs.
    public static void Validate(SimilarityInput similarityInput)
    {
        ValidateReference(similarityInput);
        ValidateAnswers(similarityInput.SavedAnswers);
    }

    private static void ValidateReference(SimilarityInput similarityInput)
    {
        if (string.IsNullOrWhiteSpace(similarityInput.QuestionString) ||
            string.IsNullOrWhiteSpace(similarityInput.SourceString) ||
            string.IsNullOrWhiteSpace(similarityInput.ReferenceString) ||
            string.IsNullOrWhiteSpace(similarityInput.RequiredPhraseString) ||
            !similarityInput.SourceString.Contains(similarityInput.RequiredPhraseString, StringComparison.OrdinalIgnoreCase) ||
            !similarityInput.ReferenceString.Contains(similarityInput.RequiredPhraseString, StringComparison.OrdinalIgnoreCase) ||
            similarityInput.ForbiddenPhraseStrings is null ||
            similarityInput.ForbiddenPhraseStrings.Count == 0 ||
            similarityInput.ForbiddenPhraseStrings.Any(phraseString => string.IsNullOrWhiteSpace(phraseString) ||
                similarityInput.ReferenceString.Contains(phraseString, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidDataException("The fixture needs a question, source, and reference that matches the fact rule.");
        }
    }

    private static void ValidateAnswers(List<SavedAnswer>? savedAnswers)
    {
        if (savedAnswers is null || savedAnswers.Count < 2)
        {
            throw new InvalidDataException("Supply at least two saved answers.");
        }

        var answerIdStrings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (SavedAnswer savedAnswer in savedAnswers)
        {
            if (savedAnswer is null || string.IsNullOrWhiteSpace(savedAnswer.IdString) ||
                string.IsNullOrWhiteSpace(savedAnswer.AnswerString) || !answerIdStrings.Add(savedAnswer.IdString))
            {
                throw new InvalidDataException($"Missing answer text or missing/duplicate ID: {savedAnswer?.IdString}.");
            }
        }
    }
}
