using System.Net;
using System.Net.Http.Json;

namespace LlmBenchmarking;

internal sealed class BenchmarkHttpMessageHandler(
    HttpStatusCode httpStatusCode = HttpStatusCode.OK) : HttpMessageHandler
{
    public List<string> RequestBodyStrings { get; } = [];

    // Keep the real SDK adapter but reply in process so no model or credentials are required.
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage httpRequestMessage,
        CancellationToken cancellationToken)
    {
        RequestBodyStrings.Add(await httpRequestMessage.Content!.ReadAsStringAsync(cancellationToken));
        if (httpStatusCode != HttpStatusCode.OK)
        {
            return new HttpResponseMessage(httpStatusCode)
            {
                Content = JsonContent.Create(new { error = new { message = "Test provider failure" } })
            };
        }

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                id = "test",
                @object = "chat.completion",
                created = 0,
                model = "test",
                choices = new[]
                {
                    new
                    {
                        index = 0,
                        message = new
                        {
                            role = "assistant",
                            content = """{"answer":"PostgreSQL","facts":["PostgreSQL"],"quote":"uses PostgreSQL"}"""
                        },
                        finish_reason = "stop"
                    }
                }
            })
        };
    }
}
