using System.Diagnostics;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace LlmBenchmarking;

public static class BenchmarkRequest
{
    public const float TemperatureFloat = 0.2f;
    public const int MaxOutputTokensInt = 768;

    // Use one client per model and preserve the case order used for both runs.
    public static async Task<List<CaseResult>> CollectAsync(
        IChatClient iChatClient,
        List<PreparedCase> preparedCases,
        CancellationToken cancellationToken = default)
    {
        var chatClientAgent = new ChatClientAgent(
            iChatClient,
            new ChatClientAgentOptions
            {
                Name = "ResumeBenchmark",
                ChatOptions = new ChatOptions
                {
                    Instructions = PromptPreparer.InstructionsString,
                    Temperature = TemperatureFloat,
                    MaxOutputTokens = MaxOutputTokensInt
                }
            });

        var caseResults = new List<CaseResult>();
        foreach (PreparedCase preparedCase in preparedCases)
        {
            cancellationToken.ThrowIfCancellationRequested();
            BenchmarkCase benchmarkCase = preparedCase.BenchmarkCase;
            AgentResponse? agentResponse = null;
            string? responseString = null;
            string? errorString = null;
            var stopwatch = Stopwatch.StartNew();
            try
            {
                agentResponse = await RequestAsync(
                    chatClientAgent,
                    preparedCase,
                    cancellationToken);
                responseString = agentResponse.Messages.LastOrDefault(chatMessage =>
                    chatMessage.Role == ChatRole.Assistant)?.Text;

                if (agentResponse.FinishReason == ChatFinishReason.Length)
                {
                    errorString = "The response ended at the output token limit.";
                }
                else if (string.IsNullOrWhiteSpace(responseString))
                {
                    errorString = "The provider returned no final assistant text.";
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                errorString = $"The request exceeded the {AiClientFactory.RequestTimeoutSeconds}-second limit.";
            }
            catch (Exception errorException) when (errorException is not OperationCanceledException)
            {
                errorString = errorException.Message;
            }

            caseResults.Add(new CaseResult(
                CaseIdString: benchmarkCase.IdString,
                QuestionString: benchmarkCase.QuestionString,
                ExpectedFactCountInt: benchmarkCase.ExpectedFactStrings.Count,
                ClosedFormBool: benchmarkCase.ClosedFormBool,
                RawResponseString: responseString,
                FinishReasonString: agentResponse?.FinishReason?.ToString(),
                InputTokenCountLong: agentResponse?.Usage?.InputTokenCount,
                OutputTokenCountLong: agentResponse?.Usage?.OutputTokenCount,
                LatencyMillisecondsDouble: stopwatch.Elapsed.TotalMilliseconds,
                ErrorString: errorString,
                CaseScore: null));
        }

        return caseResults;
    }

    // Without a supplied session each request starts a fresh conversation.
    private static async Task<AgentResponse> RequestAsync(
        ChatClientAgent chatClientAgent,
        PreparedCase preparedCase,
        CancellationToken cancellationToken)
    {
        using var deadlineCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadlineCancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(AiClientFactory.RequestTimeoutSeconds));
        return await chatClientAgent.RunAsync(
            preparedCase.PromptString,
            cancellationToken: deadlineCancellationTokenSource.Token);
    }
}
