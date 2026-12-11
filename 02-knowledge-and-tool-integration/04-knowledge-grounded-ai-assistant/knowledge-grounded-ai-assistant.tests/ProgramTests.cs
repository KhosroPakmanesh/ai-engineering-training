using System.Text.Json;
using ResumeKnowledgeAssistant.Tests.TestData;
using ResumeRag;
using ResumeRag.Stores;
using Xunit;

namespace ResumeKnowledgeAssistant.Tests;

public sealed class ProgramTests
{
    private const string ProfileSourceString = "mcp:list_skills:alex";
    private const string PostgresQuoteString =
        "Alex used PostgreSQL to store book availability and reservation windows.";
    private const string DockerQuoteString =
        "Alex used Docker to package the library reservation API so library volunteers could run the same build at each branch.";

    [Fact]
    public async Task The_four_routes_use_real_sqlite_and_mcp_and_return_checked_answers()
    {
        // Arrange
        using var temporaryLesson = new TemporaryLesson();
        using var providerResponseHandler = new ProviderResponseHandler(
            PostgresAnswer(),
            ProfileCall(),
            ProfileAnswer(),
            ProfileCall(),
            ProviderReplies.Answer(JsonSerializer.Serialize(new GroundedAnswer(
                "answered",
                [new(
                    "library-reservations.md#chunk-03",
                    DockerQuoteString)],
                [new(
                    ProfileSourceString,
                    ["Docker"])]))));
        using var httpClient = new HttpClient(providerResponseHandler);

        // Act
        List<GroundedAnswer> groundedAnswers = await Program.RunAsync(
            temporaryLesson.FolderString,
            ProviderReplies.EmbeddingProviderSettings,
            ProviderReplies.ChatProviderSettings,
            httpClient);
        using var sqliteChunkStore = new SqliteChunkStore(Path.Combine(
            temporaryLesson.FolderString,
            "assistant-chunks.db"));
        List<RetrievedChunk> retrievedChunks = await sqliteChunkStore.SearchAsync(
            [0, 1, 0],
            3);

        // Assert
        Assert.Equal(
            "library-reservations.md#chunk-03",
            retrievedChunks[0].DocumentChunk.ChunkIdString);
        Assert.Equal(
            1.0,
            retrievedChunks[0].ScoreDouble);
        Assert.Equal(
            ["answered", "answered", "answered", "insufficient_evidence"],
            groundedAnswers.Select(groundedAnswer => groundedAnswer.StatusString));
        Assert.Equal(
            PostgresQuoteString,
            Assert.Single(groundedAnswers[0].DocumentCitations).QuoteString);
        Assert.Equal(
            ["C#", ".NET", "PostgreSQL", "Docker"],
            Assert.Single(groundedAnswers[1].ProfileCitations).SkillStrings);
        Assert.Equal(
            DockerQuoteString,
            Assert.Single(groundedAnswers[2].DocumentCitations).QuoteString);
        Assert.Equal(
            ["Docker"],
            Assert.Single(groundedAnswers[2].ProfileCitations).SkillStrings);
        Assert.Empty(groundedAnswers[3].DocumentCitations);
        Assert.Empty(groundedAnswers[3].ProfileCitations);
        Assert.Equal(
            2,
            providerResponseHandler.EmbeddingRequestJsonElements.Count);
        Assert.Equal(
            3,
            providerResponseHandler.EmbeddingRequestJsonElements[1].GetProperty("input").GetArrayLength());
        Assert.Equal(
            5,
            providerResponseHandler.ChatRequestJsonElements.Count);
        Assert.Equal(
            "json_schema",
            providerResponseHandler.ChatRequestJsonElements[0]
                .GetProperty("response_format")
                .GetProperty("type")
                .GetString());
        Assert.Equal(
            "library-reservations.md#chunk-02",
            Assert.Single(ReadPrompt(providerResponseHandler.ChatRequestJsonElements[0])
                .GetProperty("documents").EnumerateArray()).GetProperty("id").GetString());
        Assert.False(providerResponseHandler.ChatRequestJsonElements[0].TryGetProperty(
            "tools",
            out _));
        Assert.Empty(ReadPrompt(providerResponseHandler.ChatRequestJsonElements[2])
            .GetProperty("documents")
            .EnumerateArray());
        JsonElement profileCallJsonElement = providerResponseHandler.ChatRequestJsonElements[3];
        Assert.Equal(
            "list_skills",
            Assert.Single(profileCallJsonElement.GetProperty("tools").EnumerateArray())
                .GetProperty("function").GetProperty("name").GetString());
        Assert.False(ReadPrompt(profileCallJsonElement).TryGetProperty(
            "documents",
            out _));
        Assert.Equal(
            "Docker",
            Assert.Single(ReadPrompt(providerResponseHandler.ChatRequestJsonElements[4])
                .GetProperty("profile").GetProperty("skills").EnumerateArray()).GetString());
        Assert.False(Directory.Exists(Path.Combine(
            temporaryLesson.FolderString,
            "Server",
            "data",
            "versions")));
    }

    [Fact]
    public async Task A_missing_combined_document_stops_before_its_tool_and_a_warm_index_skips_document_embeddings()
    {
        // Arrange
        using var temporaryLesson = new TemporaryLesson();
        string documentPathString = Path.Combine(
            temporaryLesson.FolderString,
            "SampleData",
            "Documents",
            "library-reservations.md");
        string documentString = await File.ReadAllTextAsync(documentPathString);
        await File.WriteAllTextAsync(
            documentPathString,
            documentString.Replace(
                "Docker",
                "a container image",
                StringComparison.Ordinal));
        using var coldProviderResponseHandler = new ProviderResponseHandler(
            PostgresAnswer(),
            ProfileCall(),
            ProfileAnswer());
        using var coldHttpClient = new HttpClient(coldProviderResponseHandler);
        await Program.RunAsync(
            temporaryLesson.FolderString,
            ProviderReplies.EmbeddingProviderSettings,
            ProviderReplies.ChatProviderSettings,
            coldHttpClient);
        using var warmProviderResponseHandler = new ProviderResponseHandler(
            PostgresAnswer(),
            ProfileCall(),
            ProfileAnswer());
        using var warmHttpClient = new HttpClient(warmProviderResponseHandler);

        // Act
        List<GroundedAnswer> groundedAnswers = await Program.RunAsync(
            temporaryLesson.FolderString,
            ProviderReplies.EmbeddingProviderSettings,
            ProviderReplies.ChatProviderSettings,
            warmHttpClient);

        // Assert
        Assert.Equal(
            "insufficient_evidence",
            groundedAnswers[2].StatusString);
        Assert.Empty(groundedAnswers[2].ProfileCitations);
        Assert.Equal(
            3,
            warmProviderResponseHandler.ChatRequestJsonElements.Count);
        JsonElement queryJsonElement = Assert.Single(warmProviderResponseHandler.EmbeddingRequestJsonElements);
        Assert.Equal(
            3,
            queryJsonElement.GetProperty("input").GetArrayLength());
    }

    [Fact]
    public async Task Available_documents_and_a_missing_profile_skill_stop_before_the_combined_answer_call()
    {
        // Arrange
        using var temporaryLesson = new TemporaryLesson();
        string profilePathString = Path.Combine(
            temporaryLesson.FolderString,
            "Server",
            "SampleData",
            "profiles.json");
        string profileString = await File.ReadAllTextAsync(profilePathString);
        await File.WriteAllTextAsync(
            profilePathString,
            profileString.Replace(
                ", \"Docker\"",
                "",
                StringComparison.Ordinal));
        using var providerResponseHandler = new ProviderResponseHandler(
            PostgresAnswer(),
            ProfileCall(),
            ProfileAnswer(["C#", ".NET", "PostgreSQL"]),
            ProfileCall());
        using var httpClient = new HttpClient(providerResponseHandler);

        // Act
        List<GroundedAnswer> groundedAnswers = await Program.RunAsync(
            temporaryLesson.FolderString,
            ProviderReplies.EmbeddingProviderSettings,
            ProviderReplies.ChatProviderSettings,
            httpClient);

        // Assert
        Assert.Equal(
            "insufficient_evidence",
            groundedAnswers[2].StatusString);
        Assert.Empty(groundedAnswers[2].DocumentCitations);
        Assert.Empty(groundedAnswers[2].ProfileCitations);
        Assert.Equal(
            4,
            providerResponseHandler.ChatRequestJsonElements.Count);
    }

    [Fact]
    public async Task Invalid_source_stops_before_any_provider_request()
    {
        // Arrange
        using var temporaryLesson = new TemporaryLesson();
        await File.WriteAllTextAsync(
            Path.Combine(
                temporaryLesson.FolderString,
                "SampleData",
                "Documents",
                "invalid.md"),
            "A project note without a heading.");
        using var providerResponseHandler = new ProviderResponseHandler();
        using var httpClient = new HttpClient(providerResponseHandler);

        // Act
        // Assert
        InvalidDataException errorException = await Assert.ThrowsAsync<InvalidDataException>(() => Program.RunAsync(
            temporaryLesson.FolderString,
            ProviderReplies.EmbeddingProviderSettings,
            ProviderReplies.ChatProviderSettings,
            httpClient));
        Assert.Contains(
            "heading",
            errorException.Message);
        Assert.Empty(providerResponseHandler.ChatRequestJsonElements);
        Assert.Empty(providerResponseHandler.EmbeddingRequestJsonElements);
    }

    // The test responses use literal source values so production code cannot supply its own expectations.
    private static string PostgresAnswer()
    {
        return ProviderReplies.Answer(JsonSerializer.Serialize(new GroundedAnswer(
            "answered",
            [new(
                "library-reservations.md#chunk-02",
                PostgresQuoteString)],
            [])));
    }

    private static string ProfileCall()
    {
        return ProviderReplies.ToolCall(("list_skills", """{"profileIdString":"alex"}"""));
    }

    private static string ProfileAnswer(List<string>? skillStrings = null)
    {
        return ProviderReplies.Answer(JsonSerializer.Serialize(new GroundedAnswer(
            "answered",
            [],
            [new(
                ProfileSourceString,
                skillStrings ?? ["C#", ".NET", "PostgreSQL", "Docker"])])));
    }

    // Inspect the user message after the actual provider adapter converted the native request.
    private static JsonElement ReadPrompt(JsonElement requestJsonElement)
    {
        JsonElement[] messageJsonElements = requestJsonElement.GetProperty("messages").EnumerateArray().ToArray();
        Assert.Equal(
            2,
            messageJsonElements.Length);
        Assert.Equal(
            "user",
            messageJsonElements[1].GetProperty("role").GetString());
        string promptString = messageJsonElements[1].GetProperty("content").GetString()!;
        using JsonDocument promptJsonDocument = JsonDocument.Parse(promptString);
        return promptJsonDocument.RootElement.Clone();
    }
}
