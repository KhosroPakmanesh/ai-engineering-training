using System.Net;
using System.Net.Http.Json;

namespace LlmAsAJudge;

internal sealed class JudgeHttpMessageHandler(
    string replyString,
    string finishReasonString = "stop") : HttpMessageHandler
{
    public List<string> RequestBodyStrings { get; } = [];

    // Return the judge's wire format without a paid request.
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage httpRequestMessage,
        CancellationToken cancellationToken)
    {
        RequestBodyStrings.Add(await httpRequestMessage.Content!.ReadAsStringAsync(cancellationToken));
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                id = "judge-test",
                @object = "chat.completion",
                created = 0,
                model = "test/judge",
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
                }
            })
        };
    }
}
