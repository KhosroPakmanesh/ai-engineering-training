namespace LlmAsAJudge;

public static class JudgeCaseValidator
{
    public const int MaximumCaseCountInt = 4;

    // Check the full set before any work reaches the judge.
    public static void Validate(List<JudgeCase> judgeCases)
    {
        ValidateCaseCount(judgeCases);
        ValidateCaseText(judgeCases);
        ValidateHumanRatings(judgeCases);
    }

    private static void ValidateCaseCount(List<JudgeCase> judgeCases)
    {
        if (judgeCases.Count is < 1 or > MaximumCaseCountInt)
        {
            throw new InvalidDataException($"Supply 1 to {MaximumCaseCountInt} saved answers for this exercise.");
        }
    }

    private static void ValidateCaseText(List<JudgeCase> judgeCases)
    {
        var caseIdStrings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (JudgeCase judgeCase in judgeCases)
        {
            if (judgeCase is null || string.IsNullOrWhiteSpace(judgeCase.IdString) ||
                !caseIdStrings.Add(judgeCase.IdString) || string.IsNullOrWhiteSpace(judgeCase.QuestionString) ||
                string.IsNullOrWhiteSpace(judgeCase.SourceString) || string.IsNullOrWhiteSpace(judgeCase.AnswerString) ||
                string.IsNullOrWhiteSpace(judgeCase.HumanNotesString))
            {
                throw new InvalidDataException($"Missing text or missing/duplicate case ID: {judgeCase?.IdString}.");
            }
        }
    }

    private static void ValidateHumanRatings(List<JudgeCase> judgeCases)
    {
        foreach (JudgeCase judgeCase in judgeCases)
        {
            if (judgeCase.HumanGroundednessInt is < 1 or > 5 || judgeCase.HumanRelevanceInt is < 1 or > 5)
            {
                throw new InvalidDataException($"Case {judgeCase.IdString} needs human ratings from 1 to 5.");
            }
        }
    }
}
