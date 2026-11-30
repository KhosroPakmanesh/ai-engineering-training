namespace TextSimilarityEvaluation;

public static class AnswerFactChecker
{
    // This small rule catches the fixture's known contradiction even when the wording is similar.
    public static bool Check(
        SimilarityInput similarityInput,
        string answerString)
    {
        return answerString.Contains(
            similarityInput.RequiredPhraseString,
            StringComparison.OrdinalIgnoreCase) &&
            similarityInput.ForbiddenPhraseStrings.All(phraseString =>
                !answerString.Contains(
                    phraseString,
                    StringComparison.OrdinalIgnoreCase));
    }
}
