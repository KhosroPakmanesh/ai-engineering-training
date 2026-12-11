using System.Net;
using System.Text;

internal sealed class ResumeResponseHandler(params string[] responseStrings) : HttpMessageHandler
{
    public List<string> RequestBodyStrings { get; } = [];
    public Action<int>? BeforeResponseAction { get; init; }

    // An unexpected request fails locally and is still counted by the test.
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage httpRequestMessage,
        CancellationToken cancellationToken)
    {
        RequestBodyStrings.Add(await httpRequestMessage.Content!.ReadAsStringAsync(cancellationToken));
        BeforeResponseAction?.Invoke(RequestBodyStrings.Count);
        cancellationToken.ThrowIfCancellationRequested();

        if (RequestBodyStrings.Count > responseStrings.Length)
        {
            throw new InvalidOperationException("The test did not provide another model response.");
        }

        return new(HttpStatusCode.OK)
        {
            Content = new StringContent(
                responseStrings[RequestBodyStrings.Count - 1],
                Encoding.UTF8,
                "application/json")
        };
    }
}
