using System.Text.Json;
using System.Text.RegularExpressions;
using Json.Schema;
using ResumeRag;

namespace ResumeKnowledgeAssistant;

public static class AnswerValidator
{
    // Check the original JSON before conversion can discard unknown or duplicate fields.
    public static void ValidateSchema(
        string answerString,
        JsonSchema answerJsonSchema)
    {
        using JsonDocument answerJsonDocument = JsonDocument.Parse(
            answerString,
            new JsonDocumentOptions
            {
                AllowDuplicateProperties = false
            });
        EvaluationResults evaluationResults = answerJsonSchema.Evaluate(answerJsonDocument.RootElement);
        if (!evaluationResults.IsValid)
        {
            throw new InvalidDataException("The answer does not match answer.schema.json.");
        }
    }

    // Each route has its own citation requirements, even when the JSON has the correct shape.
    public static void ValidateEvidence(
        GroundedAnswer groundedAnswer,
        AssistantQuestion assistantQuestion,
        List<RetrievedChunk> selectedRetrievedChunks,
        ProfileCitation? expectedProfileCitation)
    {
        if (groundedAnswer.StatusString == GroundedAnswer.InsufficientEvidenceString)
        {
            if (groundedAnswer.DocumentCitations.Count != 0 || groundedAnswer.ProfileCitations.Count != 0)
            {
                throw new InvalidDataException("An abstention must leave both evidence arrays empty.");
            }

            return;
        }

        ValidateDocumentEvidence(
            groundedAnswer.DocumentCitations,
            assistantQuestion,
            selectedRetrievedChunks);
        ValidateProfileEvidence(
            groundedAnswer.ProfileCitations,
            assistantQuestion,
            expectedProfileCitation);
    }

    // An admitted passage ID and a verbatim excerpt must both match the source.
    private static void ValidateDocumentEvidence(
        List<DocumentCitation> documentCitations,
        AssistantQuestion assistantQuestion,
        List<RetrievedChunk> selectedRetrievedChunks)
    {
        if (!assistantQuestion.RequiresDocumentsBool && documentCitations.Count == 0)
        {
            return;
        }

        if (!assistantQuestion.RequiresDocumentsBool ||
            documentCitations is not [DocumentCitation documentCitation])
        {
            throw new InvalidDataException("The answer has the wrong number of document citations for this question.");
        }

        RetrievedChunk? citedRetrievedChunk = selectedRetrievedChunks.Find(retrievedChunk =>
            retrievedChunk.DocumentChunk.ChunkIdString == documentCitation.SourceIdString);
        if (citedRetrievedChunk is null)
        {
            throw new InvalidDataException("The document citation refers to an unknown or excluded passage.");
        }

        string skillPatternString =
            @"(?<![\p{L}\p{N}_])" + Regex.Escape(assistantQuestion.SkillString!) + @"(?![\p{L}\p{N}_])";
        if (documentCitation.QuoteString.Length < 20 ||
            documentCitation.QuoteString != documentCitation.QuoteString.Trim() ||
            documentCitation.QuoteString.Any(char.IsControl) ||
            !citedRetrievedChunk.DocumentChunk.TextString.Contains(
                documentCitation.QuoteString,
                StringComparison.Ordinal) ||
            !Regex.IsMatch(
                documentCitation.QuoteString,
                skillPatternString,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            throw new InvalidDataException("Use a verbatim excerpt that names the requested skill.");
        }
    }

    // The tool's checked values and application-assigned source ID are the only accepted profile evidence.
    private static void ValidateProfileEvidence(
        List<ProfileCitation> profileCitations,
        AssistantQuestion assistantQuestion,
        ProfileCitation? expectedProfileCitation)
    {
        if (!assistantQuestion.RequiresProfileBool && profileCitations.Count == 0)
        {
            return;
        }

        if (!assistantQuestion.RequiresProfileBool ||
            expectedProfileCitation is null ||
            profileCitations is not [ProfileCitation profileCitation] ||
            profileCitation.SourceIdString != expectedProfileCitation.SourceIdString ||
            !profileCitation.SkillStrings.SequenceEqual(
                expectedProfileCitation.SkillStrings,
                StringComparer.Ordinal))
        {
            throw new InvalidDataException("The profile citation and skills must match the checked tool result.");
        }
    }
}
