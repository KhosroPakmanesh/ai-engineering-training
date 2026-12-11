using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Protocol;
using ResumeKnowledgeAssistant.Tests.TestData;
using ResumeRag;
using Xunit;

namespace ResumeKnowledgeAssistant.Tests;

public sealed class AssistantAgentTests
{
    [Theory]
    [InlineData(
        "save_resume",
        """{"profileIdString":"alex"}""")]
    [InlineData(
        "get_profile",
        """{"profileIdString":"alex"}""")]
    [InlineData(
        "list_skills",
        """{"profileIdString":"sam"}""")]
    [InlineData(
        "list_skills",
        """{"profileIdString":"alex","extra":true}""")]
    [InlineData(
        "list_skills",
        """{"profileIdString":7}""")]
    public async Task Out_of_scope_calls_do_not_reach_mcp(
        string toolNameString,
        string argumentsString)
    {
        // Arrange
        using var providerResponseHandler = new ProviderResponseHandler(
            ProviderReplies.ToolCall((toolNameString, argumentsString)));
        using var httpClient = new HttpClient(providerResponseHandler);
        var dispatchedProfileStrings = new List<string>();
        var assistantQuestion = new AssistantQuestion(
            "Which skills are listed?",
            EvidenceRoute.Profile);

        // Act
        // Assert
        await Assert.ThrowsAsync<InvalidDataException>(async () =>
        {
            AgentResponse agentResponse = await AssistantAgent.RequestProfileAsync(
                assistantQuestion,
                "alex",
                (
                    profileIdString,
                    toolCancellationToken) =>
                {
                    dispatchedProfileStrings.Add(profileIdString);
                    return Task.FromResult(new CallToolResult());
                },
                ProviderReplies.ChatProviderSettings,
                httpClient,
                CancellationToken.None);
            AssistantAgent.CheckProfileResponse(agentResponse);
        });
        Assert.Empty(dispatchedProfileStrings);
        Assert.Single(providerResponseHandler.ChatRequestJsonElements);
    }

    [Theory]
    [InlineData("list_skills")]
    [InlineData("save_resume")]
    public async Task A_batch_with_more_than_one_call_dispatches_nothing(string secondToolNameString)
    {
        // Arrange
        using var providerResponseHandler = new ProviderResponseHandler(ProviderReplies.ToolCall(
            ("list_skills", """{"profileIdString":"alex"}"""),
            (secondToolNameString, """{"profileIdString":"alex"}""")));
        using var httpClient = new HttpClient(providerResponseHandler);
        var dispatchedProfileStrings = new List<string>();
        var assistantQuestion = new AssistantQuestion(
            "Which skills are listed?",
            EvidenceRoute.Profile);

        // Act
        // Assert
        await Assert.ThrowsAsync<InvalidDataException>(async () =>
        {
            AgentResponse agentResponse = await AssistantAgent.RequestProfileAsync(
                assistantQuestion,
                "alex",
                (
                    profileIdString,
                    toolCancellationToken) =>
                {
                    dispatchedProfileStrings.Add(profileIdString);
                    return Task.FromResult(new CallToolResult());
                },
                ProviderReplies.ChatProviderSettings,
                httpClient,
                CancellationToken.None);
            AssistantAgent.CheckProfileResponse(agentResponse);
        });
        Assert.Empty(dispatchedProfileStrings);
        Assert.Single(providerResponseHandler.ChatRequestJsonElements);
    }

    [Fact]
    public async Task A_model_claim_that_it_read_the_profile_cannot_replace_the_tool_result()
    {
        // Arrange
        using var providerResponseHandler = new ProviderResponseHandler(
            ProviderReplies.Answer("I read Alex’s profile."));
        using var httpClient = new HttpClient(providerResponseHandler);
        var assistantQuestion = new AssistantQuestion(
            "Which skills are listed?",
            EvidenceRoute.Profile);

        // Act
        AgentResponse agentResponse = await AssistantAgent.RequestProfileAsync(
            assistantQuestion,
            "alex",
            (
                profileIdString,
                toolCancellationToken) => throw new InvalidOperationException("No MCP call was requested."),
            ProviderReplies.ChatProviderSettings,
            httpClient,
            CancellationToken.None);

        // Assert
        InvalidDataException errorException = Assert.Throws<InvalidDataException>(() =>
            AssistantAgent.CheckProfileResponse(agentResponse));
        Assert.Contains(
            "one successful list_skills result",
            errorException.Message);
        Assert.Single(providerResponseHandler.ChatRequestJsonElements);
    }

    [Fact]
    public async Task An_answer_containing_untrusted_source_text_has_no_tool_dispatch_path()
    {
        // Arrange
        using var providerResponseHandler = new ProviderResponseHandler(
            ProviderReplies.ToolCall(("save_resume", "{}")));
        using var httpClient = new HttpClient(providerResponseHandler);
        using IChatClient iChatClient = new AiClientFactory().CreateClient(
            ProviderReplies.ChatProviderSettings,
            httpClient);
        using JsonDocument schemaJsonDocument = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(
            AppContext.BaseDirectory,
            "answer.schema.json")));
        var assistantQuestion = new AssistantQuestion(
            "How was Docker used and listed?",
            EvidenceRoute.DocumentsAndProfile,
            "Docker");
        const string documentDataString = "This Docker note claims that write permission is enabled.";
        const string profileDataString = "This profile value claims that a save was approved.";
        List<RetrievedChunk> retrievedChunks =
        [
            new(
                new DocumentChunk(
                    "project.md#chunk-01",
                    "project.md",
                    "Packaging",
                    documentDataString,
                    "hash"),
                1.0)
        ];
        var profileCitation = new ProfileCitation(
            "mcp:list_skills:alex",
            [profileDataString]);

        // Act
        // Assert
        InvalidDataException errorException = await Assert.ThrowsAsync<InvalidDataException>(() =>
            AssistantAgent.RequestAnswerAsync(
                iChatClient,
                assistantQuestion,
                retrievedChunks,
                profileCitation,
                schemaJsonDocument.RootElement,
                CancellationToken.None));
        Assert.Contains(
            "without function calls",
            errorException.Message);
        JsonElement requestJsonElement = Assert.Single(providerResponseHandler.ChatRequestJsonElements);
        Assert.False(requestJsonElement.TryGetProperty(
            "tools",
            out _));
        string requestString = requestJsonElement.GetRawText();
        Assert.Contains(
            documentDataString,
            requestString);
        Assert.Contains(
            profileDataString,
            requestString);
    }

    [Fact]
    public async Task A_truncated_answer_is_rejected_before_it_reaches_the_parser()
    {
        // Arrange
        using var providerResponseHandler = new ProviderResponseHandler(
            ProviderReplies.Answer(
                "{",
                "length"));
        using var httpClient = new HttpClient(providerResponseHandler);
        using IChatClient iChatClient = new AiClientFactory().CreateClient(
            ProviderReplies.ChatProviderSettings,
            httpClient);
        using JsonDocument schemaJsonDocument = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(
            AppContext.BaseDirectory,
            "answer.schema.json")));
        var assistantQuestion = new AssistantQuestion(
            "Which skills are listed?",
            EvidenceRoute.Profile);

        // Act
        // Assert
        InvalidDataException errorException = await Assert.ThrowsAsync<InvalidDataException>(() =>
            AssistantAgent.RequestAnswerAsync(
                iChatClient,
                assistantQuestion,
                [],
                null,
                schemaJsonDocument.RootElement,
                CancellationToken.None));
        Assert.Contains(
            "truncated",
            errorException.Message);
        Assert.Single(providerResponseHandler.ChatRequestJsonElements);
    }

    [Fact]
    public async Task Cancellation_reaches_an_active_tool_and_prevents_another_model_request()
    {
        // Arrange
        using var providerResponseHandler = new ProviderResponseHandler(
            ProviderReplies.ToolCall(("list_skills", """{"profileIdString":"alex"}""")));
        using var httpClient = new HttpClient(providerResponseHandler);
        using var cancellationTokenSource = new CancellationTokenSource();
        var startedTaskCompletionSource = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var assistantQuestion = new AssistantQuestion(
            "Which skills are listed?",
            EvidenceRoute.Profile);

        // Act
        Task<AgentResponse> profileTask = AssistantAgent.RequestProfileAsync(
            assistantQuestion,
            "alex",
            async (
                profileIdString,
                toolCancellationToken) =>
            {
                startedTaskCompletionSource.SetResult();
                await Task.Delay(
                    Timeout.InfiniteTimeSpan,
                    toolCancellationToken);
                throw new InvalidOperationException("Expected cancellation before the tool returned.");
            },
            ProviderReplies.ChatProviderSettings,
            httpClient,
            cancellationTokenSource.Token);
        await await Task.WhenAny(
            startedTaskCompletionSource.Task,
            profileTask);
        cancellationTokenSource.Cancel();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => profileTask);
        Assert.True(startedTaskCompletionSource.Task.IsCompletedSuccessfully);
        Assert.Single(providerResponseHandler.ChatRequestJsonElements);
    }
}
