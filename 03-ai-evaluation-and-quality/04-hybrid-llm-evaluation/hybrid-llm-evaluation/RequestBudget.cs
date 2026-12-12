using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace HybridLlmEvaluation;

internal sealed class RequestBudget : DelegatingHandler
{
    private readonly Dictionary<RequestStage, RequestTotals> _requestTotalsDictionary;
    private readonly string? _credentialString;
    private readonly RequestPacer? _requestPacer;
    private PendingRequest? _pendingRequest;

    // Count model calls and SDK transport attempts separately within this run.
    public RequestBudget(
        int calibrationCaseCountInt,
        int goldenCaseCountInt,
        int answerableGoldenCaseCountInt,
        string? credentialString = null,
        HttpMessageHandler? innerHttpMessageHandler = null,
        RequestPacer? requestPacer = null)
        : base(innerHttpMessageHandler ?? new SocketsHttpHandler
        {
            AllowAutoRedirect = false
        })
    {
        _credentialString = credentialString;
        _requestPacer = requestPacer;
        _requestTotalsDictionary = new Dictionary<RequestStage, RequestTotals>
        {
            [RequestStage.Calibration] = CreateTotals(
                RequestStage.Calibration,
                calibrationCaseCountInt * 2),
            [RequestStage.Generation] = CreateTotals(
                RequestStage.Generation,
                goldenCaseCountInt * 2),
            [RequestStage.BenchmarkJudging] = CreateTotals(
                RequestStage.BenchmarkJudging,
                answerableGoldenCaseCountInt * 4)
        };
    }

    // The lesson sends requests sequentially, with one active slot per answer or criterion.
    public bool TryBegin(
        RequestStage requestStage,
        string modelString)
    {
        if (_pendingRequest is not null)
        {
            throw new InvalidOperationException("Complete the active request before starting another.");
        }

        RequestTotals requestTotals = _requestTotalsDictionary[requestStage];
        if (requestTotals.ModelCallCountInt >= requestTotals.ModelCallLimitInt)
        {
            return false;
        }

        _pendingRequest = new PendingRequest(
            requestStage,
            modelString);
        return true;
    }

    // Observe the native chat request and guard against any unexpected extra model turn.
    public async Task<ChatResponse> ObserveAsync(
        IEnumerable<ChatMessage> chatMessages,
        ChatOptions? chatOptions,
        IChatClient innerIChatClient,
        CancellationToken cancellationToken)
    {
        PendingRequest pendingRequest = GetPendingRequest();
        if (pendingRequest.ModelCallCountInt != 0)
        {
            throw new InvalidOperationException("Each answer or criterion allows one model call.");
        }

        List<ChatMessage> requestChatMessages = chatMessages.ToList();
        pendingRequest.PromptSha256String = PromptPreparer.HashText(JsonSerializer.Serialize(new
        {
            Messages = requestChatMessages.Select(chatMessage => new
            {
                Role = chatMessage.Role.ToString(),
                chatMessage.Text
            }),
            Instructions = chatOptions?.Instructions,
            Temperature = chatOptions?.Temperature,
            MaxOutputTokens = chatOptions?.MaxOutputTokens,
            Seed = chatOptions?.Seed
        }));
        pendingRequest.TemperatureFloat = chatOptions?.Temperature;
        pendingRequest.MaxOutputTokensInt = chatOptions?.MaxOutputTokens;
        pendingRequest.ModelCallCountInt++;
        ChatResponse chatResponse = await innerIChatClient.GetResponseAsync(
            requestChatMessages,
            chatOptions,
            cancellationToken);
        pendingRequest.ChatResponse = chatResponse;
        return chatResponse;
    }

    // Keep timing, usage, and the reply even when a response cannot be accepted.
    public RequestResult Complete(
        RequestStatus requestStatus,
        string? errorString = null)
    {
        PendingRequest pendingRequest = GetPendingRequest();
        _pendingRequest = null;
        RequestTotals requestTotals = _requestTotalsDictionary[pendingRequest.RequestStage];
        _requestTotalsDictionary[pendingRequest.RequestStage] = requestTotals with
        {
            ModelCallCountInt = requestTotals.ModelCallCountInt + pendingRequest.ModelCallCountInt,
            HttpAttemptCountInt = requestTotals.HttpAttemptCountInt + pendingRequest.HttpAttemptCountInt
        };

        ChatResponse? chatResponse = pendingRequest.ChatResponse;
        return new RequestResult(
            RequestStatus: requestStatus,
            RawResponseString: Redact(chatResponse?.Text),
            FinishReasonString: chatResponse?.FinishReason?.ToString(),
            InputTokenCountLong: chatResponse?.Usage?.InputTokenCount,
            OutputTokenCountLong: chatResponse?.Usage?.OutputTokenCount,
            TotalTokenCountLong: chatResponse?.Usage?.TotalTokenCount,
            LatencyMillisecondsDouble: Stopwatch.GetElapsedTime(pendingRequest.StartTimestampLong).TotalMilliseconds,
            ModelCallCountInt: pendingRequest.ModelCallCountInt,
            HttpAttemptCountInt: pendingRequest.HttpAttemptCountInt,
            PromptSha256String: pendingRequest.PromptSha256String,
            TemperatureFloat: pendingRequest.TemperatureFloat,
            MaxOutputTokensInt: pendingRequest.MaxOutputTokensInt,
            ErrorString: Redact(errorString));
    }

    public List<RequestTotals> GetTotals()
    {
        return _requestTotalsDictionary.Values.ToList();
    }

    // Provider failures and replies can echo sent values, so remove the credential before reporting them.
    public string? Redact(string? textString)
    {
        if (textString is null || string.IsNullOrEmpty(_credentialString))
        {
            return textString;
        }

        return textString.Replace(
            _credentialString,
            "[redacted]",
            StringComparison.Ordinal);
    }

    // Pace every attempt, including SDK retries. A canceled wait sends and counts no HTTP attempt.
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage httpRequestMessage,
        CancellationToken cancellationToken)
    {
        PendingRequest pendingRequest = GetPendingRequest();
        if (pendingRequest.ModelCallCountInt == 0 || pendingRequest.HttpAttemptCountInt >= AiClientFactory.MaxRetries + 1)
        {
            throw new InvalidOperationException("The HTTP attempt budget for this model call is exhausted.");
        }

        if (_requestPacer is not null)
        {
            await _requestPacer.WaitAsync(
                pendingRequest.ModelString,
                cancellationToken);
        }

        pendingRequest.HttpAttemptCountInt++;
        return await base.SendAsync(
            httpRequestMessage,
            cancellationToken);
    }

    private PendingRequest GetPendingRequest()
    {
        return _pendingRequest ?? throw new InvalidOperationException("Start a budgeted request before using the client.");
    }

    public static RequestResult Skipped(string reasonString)
    {
        return new RequestResult(
            RequestStatus: RequestStatus.Skipped,
            RawResponseString: null,
            FinishReasonString: null,
            InputTokenCountLong: null,
            OutputTokenCountLong: null,
            TotalTokenCountLong: null,
            LatencyMillisecondsDouble: null,
            ModelCallCountInt: 0,
            HttpAttemptCountInt: 0,
            PromptSha256String: null,
            TemperatureFloat: null,
            MaxOutputTokensInt: null,
            ErrorString: reasonString);
    }

    private static RequestTotals CreateTotals(
        RequestStage requestStage,
        int modelCallLimitInt)
    {
        return new RequestTotals(
            requestStage,
            modelCallLimitInt,
            modelCallLimitInt * (AiClientFactory.MaxRetries + 1),
            0,
            0);
    }

    private sealed class PendingRequest(
        RequestStage requestStage,
        string modelString)
    {
        public RequestStage RequestStage { get; } = requestStage;
        public string ModelString { get; } = modelString;
        public long StartTimestampLong { get; } = Stopwatch.GetTimestamp();
        public int ModelCallCountInt
        {
            get;
            set;
        }

        public int HttpAttemptCountInt
        {
            get;
            set;
        }

        public ChatResponse? ChatResponse
        {
            get;
            set;
        }

        public string? PromptSha256String
        {
            get;
            set;
        }

        public float? TemperatureFloat
        {
            get;
            set;
        }

        public int? MaxOutputTokensInt
        {
            get;
            set;
        }

    }
}
