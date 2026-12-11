using System.Text.RegularExpressions;
using ResumeRag;

namespace ResumeKnowledgeAssistant;

public static class AssistantInputsValidator
{
    // The topic for retrieval and the tool route are explicit lesson inputs.
    public static void Validate(
        List<SourceDocument> sourceDocuments,
        List<AssistantQuestion> assistantQuestions)
    {
        ValidateDocuments(sourceDocuments);
        ValidateQuestions(assistantQuestions);
    }

    // Stable filenames become part of the citation IDs shown to the model.
    private static void ValidateDocuments(List<SourceDocument> sourceDocuments)
    {
        if (sourceDocuments.Count is < 1 or > 20)
        {
            throw new InvalidDataException("Provide 1 to 20 project notes.");
        }

        foreach (SourceDocument sourceDocument in sourceDocuments)
        {
            if (!Regex.IsMatch(
                    sourceDocument.FilenameString,
                    @"\A[a-z0-9][a-z0-9-]*\.md\z") ||
                !sourceDocument.TextString.StartsWith(
                    "# ",
                    StringComparison.Ordinal) ||
                sourceDocument.TextString.Length > 20_000)
            {
                throw new InvalidDataException(
                    "Each project note needs a lowercase Markdown filename, a heading, and at most 20,000 characters.");
            }
        }
    }

    // An ambiguous route would make both the request budget and required evidence unclear.
    private static void ValidateQuestions(List<AssistantQuestion> assistantQuestions)
    {
        if (assistantQuestions.Count is < 1 or > 4)
        {
            throw new InvalidDataException("Provide 1 to 4 questions.");
        }

        foreach (AssistantQuestion assistantQuestion in assistantQuestions)
        {
            if (string.IsNullOrWhiteSpace(assistantQuestion.TextString) || assistantQuestion.TextString.Length > 300 ||
                !Enum.IsDefined(assistantQuestion.EvidenceRoute))
            {
                throw new InvalidDataException("Each question needs a route and 1 to 300 characters of text.");
            }

            if (assistantQuestion.RequiresDocumentsBool)
            {
                if (string.IsNullOrWhiteSpace(assistantQuestion.SkillString) ||
                    assistantQuestion.SkillString.Length > 60 ||
                    !assistantQuestion.TextString.Contains(
                        assistantQuestion.SkillString,
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("Each document question must name its retrieval skill.");
                }
            }
            else if (assistantQuestion.SkillString is not null)
            {
                throw new InvalidDataException("A profile-only question lists all skills without a retrieval skill.");
            }
        }
    }
}
