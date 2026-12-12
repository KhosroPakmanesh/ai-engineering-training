using Microsoft.Extensions.AI;

internal sealed class GroqProvider : IAiProviderStrategy
{
    public string NameString => "Groq";
    public string SettingsPrefixString => "GROQ";
    public Uri EndpointUri { get; } = new("https://api.groq.com/openai/v1");
    public string EmbeddingProviderNameString => GeminiProvider.ProviderNameString;

    // Keep the Groq API key on HTTPS when the learner uses a custom base URL.
    public Uri GetEndpoint(IReadOnlyDictionary<string, string> settingStringsDictionary)
    {
        if (!settingStringsDictionary.TryGetValue(
            "GROQ_BASE_URL",
            out string? baseUrlString))
        {
            return EndpointUri;
        }

        if (!Uri.TryCreate(
            baseUrlString,
            UriKind.Absolute,
            out Uri? endpointUri) ||
            endpointUri.Scheme != Uri.UriSchemeHttps ||
            endpointUri.UserInfo.Length != 0 ||
            endpointUri.Query.Length != 0 ||
            endpointUri.Fragment.Length != 0)
        {
            throw new InvalidOperationException(
                "Set GROQ_BASE_URL to an absolute HTTPS base URL without credentials, a query, or a fragment " +
                "in shared/shared/.env, then rebuild. No requests were made.");
        }

        return endpointUri;
    }

    // Groq uses the common SDK and omits the unsupported zero penalties sent by evaluators.
    public IChatClient CreateClient(
        ProviderSettings providerSettings,
        HttpClient? httpClient)
    {
        IChatClient iChatClient = OpenAiCompatibleClient.CreateClient(
            providerSettings,
            httpClient);
        return iChatClient.AsBuilder()
            .ConfigureOptions(OpenAiCompatibleClient.OmitDefaultChatPenalties)
            .Build();
    }

    // The configuration normally resolves Gemini settings before the factory is called.
    public IEmbeddingGenerator<string, Embedding<float>> CreateEmbeddingGenerator(
        ProviderSettings providerSettings,
        HttpClient? httpClient)
    {
        throw new InvalidOperationException(
            "Groq mode uses Gemini embeddings. Resolve GEMINI_API_KEY and GEMINI_EMBEDDING_MODEL through SettingsReader.");
    }
}
