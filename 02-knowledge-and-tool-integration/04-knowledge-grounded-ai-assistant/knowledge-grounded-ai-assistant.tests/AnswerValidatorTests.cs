using System.Text.Json;
using Json.Schema;
using ResumeRag;
using Xunit;

namespace ResumeKnowledgeAssistant.Tests;

public sealed class AnswerValidatorTests
{
    private const string SourceIdString = "library.md#chunk-01";
    private const string QuoteString = "Alex used Docker to package the library reservation API.";
    private const string ProfileSourceIdString = "mcp:list_skills:alex";

    [Theory]
    [InlineData("""{"status":"answered","documentEvidence":[],"profileEvidence":[],"extra":"a claim"}""")]
    [InlineData("""{"status":"answered","documentEvidence":[],"profileEvidence":{}}""")]
    public async Task Extra_fields_and_wrong_types_fail_schema_validation(string answerString)
    {
        // Arrange
        JsonSchema answerJsonSchema = await ReadSchemaAsync();

        // Act
        // Assert
        Assert.Throws<InvalidDataException>(() => AnswerValidator.ValidateSchema(
            answerString,
            answerJsonSchema));
    }

    [Fact]
    public async Task Duplicate_fields_fail_before_record_conversion()
    {
        // Arrange
        JsonSchema answerJsonSchema = await ReadSchemaAsync();
        const string answerString = """
            {"status":"answered","status":"insufficient_evidence","documentEvidence":[],"profileEvidence":[]}
            """;

        // Act
        // Assert
        Assert.ThrowsAny<JsonException>(() => AnswerValidator.ValidateSchema(
            answerString,
            answerJsonSchema));
    }

    [Theory]
    [InlineData(
        "library.md#chunk-02",
        QuoteString,
        "unknown or excluded passage")]
    [InlineData(
        SourceIdString,
        "Alex used Docker to store all books.",
        "verbatim excerpt")]
    public void Document_evidence_must_match_an_admitted_passage(
        string citedSourceIdString,
        string citedQuoteString,
        string expectedErrorString)
    {
        // Arrange
        var assistantQuestion = new AssistantQuestion(
            "How did Alex use Docker?",
            EvidenceRoute.Documents,
            "Docker");
        var groundedAnswer = new GroundedAnswer(
            "answered",
            [new(
                citedSourceIdString,
                citedQuoteString)],
            []);

        // Act
        // Assert
        InvalidDataException errorException = Assert.Throws<InvalidDataException>(() =>
            AnswerValidator.ValidateEvidence(
                groundedAnswer,
                assistantQuestion,
                AdmittedPassages(),
                null));
        Assert.Contains(
            expectedErrorString,
            errorException.Message);
    }

    [Theory]
    [InlineData(
        ProfileSourceIdString,
        "PostgreSQL",
        "Docker")]
    [InlineData(
        ProfileSourceIdString,
        "Docker",
        "Kubernetes")]
    [InlineData(
        "mcp:list_skills:sam",
        "Docker",
        "PostgreSQL")]
    public void The_profile_id_and_skill_values_must_match_the_actual_tool_result_in_order(
        string citedSourceIdString,
        string firstSkillString,
        string secondSkillString)
    {
        // Arrange
        var assistantQuestion = new AssistantQuestion(
            "Which skills are listed?",
            EvidenceRoute.Profile);
        var groundedAnswer = new GroundedAnswer(
            "answered",
            [],
            [new(
                citedSourceIdString,
                [firstSkillString, secondSkillString])]);
        var profileCitation = new ProfileCitation(
            ProfileSourceIdString,
            ["Docker", "PostgreSQL"]);

        // Act
        // Assert
        InvalidDataException errorException = Assert.Throws<InvalidDataException>(() =>
            AnswerValidator.ValidateEvidence(
                groundedAnswer,
                assistantQuestion,
                [],
                profileCitation));
        Assert.Contains(
            "checked tool result",
            errorException.Message);
    }

    [Fact]
    public void A_combined_answer_cannot_omit_the_required_profile_citation()
    {
        // Arrange
        var assistantQuestion = new AssistantQuestion(
            "How did Alex use Docker and how is it listed?",
            EvidenceRoute.DocumentsAndProfile,
            "Docker");
        var groundedAnswer = new GroundedAnswer(
            "answered",
            [new(
                SourceIdString,
                QuoteString)],
            []);
        var profileCitation = new ProfileCitation(
            ProfileSourceIdString,
            ["Docker"]);

        // Act
        // Assert
        InvalidDataException errorException = Assert.Throws<InvalidDataException>(() =>
            AnswerValidator.ValidateEvidence(
                groundedAnswer,
                assistantQuestion,
                AdmittedPassages(),
                profileCitation));
        Assert.Contains(
            "checked tool result",
            errorException.Message);
    }

    [Fact]
    public void Abstention_cannot_carry_factual_claims()
    {
        // Arrange
        var assistantQuestion = new AssistantQuestion(
            "How did Alex use Docker?",
            EvidenceRoute.Documents,
            "Docker");
        var groundedAnswer = new GroundedAnswer(
            "insufficient_evidence",
            [new(
                SourceIdString,
                QuoteString)],
            []);

        // Act
        // Assert
        InvalidDataException errorException = Assert.Throws<InvalidDataException>(() =>
            AnswerValidator.ValidateEvidence(
                groundedAnswer,
                assistantQuestion,
                AdmittedPassages(),
                null));
        Assert.Contains(
            "both evidence arrays empty",
            errorException.Message);
    }

    // Keep an admitted passage distinct from the ID used in the rejection case.
    private static List<RetrievedChunk> AdmittedPassages()
    {
        return
        [
            new(
                new DocumentChunk(
                    SourceIdString,
                    "library.md",
                    "Packaging",
                    QuoteString,
                    "hash"),
                1)
        ];
    }

    // Check answers against the exact schema copied for the application.
    private static async Task<JsonSchema> ReadSchemaAsync()
    {
        return JsonSchema.FromText(await File.ReadAllTextAsync(Path.Combine(
            AppContext.BaseDirectory,
            "answer.schema.json")));
    }
}
