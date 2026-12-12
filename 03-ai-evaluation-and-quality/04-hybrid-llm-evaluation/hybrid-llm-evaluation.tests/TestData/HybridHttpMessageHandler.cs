using System.Net;
using System.Net.Http.Json;

namespace HybridLlmEvaluation;

internal sealed class HybridHttpMessageHandler(
    Func<int, string, HttpResponseMessage> respondFunc) : HttpMessageHandler
{
    public List<string> RequestBodyStrings { get; } = [];

    // Record what actually crossed the SDK transport boundary.
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage httpRequestMessage,
        CancellationToken cancellationToken)
    {
        string bodyString = await httpRequestMessage.Content!.ReadAsStringAsync(cancellationToken);
        RequestBodyStrings.Add(bodyString);
        return respondFunc(
            RequestBodyStrings.Count - 1,
            bodyString);
    }

    public static HttpResponseMessage Reply(
        string replyString,
        string finishReasonString = "stop")
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                id = "hybrid-test",
                @object = "chat.completion",
                created = 0,
                model = "test/fixture",
                choices = new[]
                {
                    new
                    {
                        index = 0,
                        message = new
                        {
                            role = "assistant",
                            content = replyString
                        },
                        finish_reason = finishReasonString
                    }
                },
                usage = new
                {
                    prompt_tokens = 20,
                    completion_tokens = 10,
                    total_tokens = 30
                }
            })
        };
    }
}
