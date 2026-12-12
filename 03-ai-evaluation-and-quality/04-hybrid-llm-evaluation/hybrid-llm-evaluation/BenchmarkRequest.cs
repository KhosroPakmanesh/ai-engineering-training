using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace HybridLlmEvaluation;

internal static class BenchmarkRequest
{
    public const float TemperatureFloat = 0.2f;
    public const int MaxOutputTokensInt = 768;

    // Both models get the same agent configuration and response contract.
    public static ChatClientAgent CreateAgent(
        IChatClient iChatClient,
        string instructionsString,
        JsonElement schemaJsonElement)
    {
        return new ChatClientAgent(
            iChatClient,
            new ChatClientAgentOptions
            {
                Name = "ResumeBenchmark",
                ChatOptions = new ChatOptions
                {
                    Instructions = instructionsString,
                    Temperature = TemperatureFloat,
                    MaxOutputTokens = MaxOutputTokensInt,
                    ResponseFormat = ChatResponseFormat.ForJsonSchema(
                        schemaJsonElement,
                        schemaName: "resume_answer")
                }
            });
    }

    // A RunAsync call without a session starts a fresh conversation.
    public static async Task<RequestResult> RequestAsync(
        ChatClientAgent chatClientAgent,
        PreparedCase preparedCase,
        string modelString,
        RequestBudget requestBudget,
        CancellationToken cancellationToken)
    {
        if (!requestBudget.TryBegin(
                RequestStage.Generation,
                modelString))
        {
            return RequestBudget.Skipped("The live generation budget is exhausted.");
        }

        using var deadlineCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadlineCancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(AiClientFactory.RequestTimeoutSeconds));
        try
        {
            AgentResponse agentResponse = await chatClientAgent.RunAsync(
                preparedCase.PromptString,
                cancellationToken: deadlineCancellationTokenSource.Token);

            string? answerString = agentResponse.Messages.LastOrDefault(chatMessage =>
                chatMessage.Role == ChatRole.Assistant)?.Text;
            if (agentResponse.FinishReason == ChatFinishReason.Length)
            {
                return requestBudget.Complete(
                    RequestStatus.InvalidResponse,
                    "The answer ended at the output token limit.");
            }

            if (string.IsNullOrWhiteSpace(answerString))
            {
                return requestBudget.Complete(
                    RequestStatus.InvalidResponse,
                    "The provider returned no final assistant text.");
            }

            return requestBudget.Complete(RequestStatus.Completed) with
            {
                RawResponseString = requestBudget.Redact(answerString),
                InputTokenCountLong = agentResponse.Usage?.InputTokenCount,
                OutputTokenCountLong = agentResponse.Usage?.OutputTokenCount,
                TotalTokenCountLong = agentResponse.Usage?.TotalTokenCount
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return requestBudget.Complete(
                RequestStatus.TimedOut,
                $"The request exceeded the {AiClientFactory.RequestTimeoutSeconds}-second deadline.");
        }
        catch (Exception errorException) when (errorException is not OperationCanceledException)
        {
            return requestBudget.Complete(
                RequestStatus.RequestFailed,
                errorException.Message);
        }
    }
}
