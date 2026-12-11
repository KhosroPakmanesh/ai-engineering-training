using System.Text.Json;

namespace ResumeKnowledgeAssistant.Tests.TestData;

internal static class ProviderReplies
{
    public static ProviderSettings EmbeddingProviderSettings
    {
        get;
    } = SettingsReader.ParseSettings(
        [
            "AI_PROVIDER=openrouter",
            "OPENROUTER_API_KEY=test-key",
            $"OPENROUTER_EMBEDDING_MODEL={ProviderResponseHandler.EmbeddingModelString}"
        ],
        useEmbeddingModelBool: true);

    public static ProviderSettings ChatProviderSettings
    {
        get;
    } = SettingsReader.ParseSettings(
        [
            "AI_PROVIDER=openrouter",
            "OPENROUTER_API_KEY=test-key",
            $"OPENROUTER_MODEL={ProviderResponseHandler.ChatModelString}"
        ]);

    // Write the same tool-call wire format that the OpenAI-compatible provider sends.
    public static string ToolCall(params (string NameString, string ArgumentsString)[] functionValueTuples)
    {
        return CreateChatReply(
            new
            {
                role = "assistant",
                content = (string?)null,
                tool_calls = functionValueTuples.Select(
                    (
                        functionValueTuple,
                        indexInt) => new
                        {
                            id = $"tool-{indexInt}",
                            type = "function",
                            function = new
                            {
                                name = functionValueTuple.NameString,
                                arguments = functionValueTuple.ArgumentsString
                            }
                        })
            },
            "tool_calls");
    }

    public static string Answer(
        string textString,
        string finishReasonString = "stop")
    {
        return CreateChatReply(
            new
            {
                role = "assistant",
                content = textString
            },
            finishReasonString);
    }

    private static string CreateChatReply(
        object messageObject,
        string finishReasonString)
    {
        return JsonSerializer.Serialize(new
        {
            id = "lesson-test",
            @object = "chat.completion",
            created = 0,
            model = ProviderResponseHandler.ChatModelString,
            choices = new[]
            {
                new
                {
                    index = 0,
                    message = messageObject,
                    finish_reason = finishReasonString
                }
            },
            usage = new
            {
                prompt_tokens = 20,
                completion_tokens = 10,
                total_tokens = 30
            }
        });
    }
}
