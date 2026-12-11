using System.Net;
using System.Text;
using System.Text.Json;

namespace ResumeKnowledgeAssistant.Tests.TestData;

internal sealed class ProviderResponseHandler(params string[] chatResponseStrings) : HttpMessageHandler
{
    public const string EmbeddingModelString = "lesson-embedding-model";
    public const string ChatModelString = "lesson-chat-model";

    public List<JsonElement> ChatRequestJsonElements { get; } = [];
    public List<JsonElement> EmbeddingRequestJsonElements { get; } = [];

    // Keep the real provider adapter and agent in the test. Only HTTP is scripted.
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage httpRequestMessage,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using JsonDocument requestJsonDocument = JsonDocument.Parse(
            await httpRequestMessage.Content!.ReadAsStringAsync(cancellationToken));
        JsonElement requestJsonElement = requestJsonDocument.RootElement.Clone();
        string responseString;
        if (httpRequestMessage.RequestUri!.AbsolutePath.EndsWith(
            "/embeddings",
            StringComparison.Ordinal))
        {
            EmbeddingRequestJsonElements.Add(requestJsonElement);
            responseString = CreateEmbeddingResponse(requestJsonElement);
        }
        else
        {
            ChatRequestJsonElements.Add(requestJsonElement);
            if (ChatRequestJsonElements.Count > chatResponseStrings.Length)
            {
                throw new InvalidOperationException("The scripted chat-call budget was exceeded.");
            }

            responseString = chatResponseStrings[ChatRequestJsonElements.Count - 1];
        }

        return new(HttpStatusCode.OK)
        {
            Content = new StringContent(
                responseString,
                Encoding.UTF8,
                "application/json")
        };
    }

    // Give the known PostgreSQL and Docker passages different vector directions.
    private static string CreateEmbeddingResponse(JsonElement requestJsonElement)
    {
        return JsonSerializer.Serialize(new
        {
            @object = "list",
            model = EmbeddingModelString,
            data = requestJsonElement.GetProperty("input").EnumerateArray().Select(
                (
                    inputJsonElement,
                    indexInt) => new
                    {
                        @object = "embedding",
                        index = indexInt,
                        embedding = GetVector(inputJsonElement.GetString()!)
                    }),
            usage = new
            {
                prompt_tokens = 20,
                total_tokens = 20
            }
        });
    }

    private static List<float> GetVector(string inputString)
    {
        if (inputString.Contains(
            "PostgreSQL",
            StringComparison.Ordinal))
        {
            return [1, 0, 0];
        }

        if (inputString.Contains(
            "Docker",
            StringComparison.Ordinal))
        {
            return [0, 1, 0];
        }

        return [0, 0, 1];
    }
}
