using Microsoft.Extensions.AI;

// Provider implementations stay internal; lessons receive Microsoft's chat or embedding interfaces.
internal interface IAiProviderStrategy
{
    string NameString
    {
        get;
    }
    string SettingsPrefixString
    {
        get;
    }
    Uri EndpointUri
    {
        get;
    }

    string EmbeddingProviderNameString => NameString;

    // Providers with a configurable base URL can resolve it from the settings snapshot.
    Uri GetEndpoint(IReadOnlyDictionary<string, string> settingStringsDictionary)
    {
        return EndpointUri;
    }

    IChatClient CreateClient(
        ProviderSettings providerSettings,
        HttpClient? httpClient);
    IEmbeddingGenerator<string, Embedding<float>> CreateEmbeddingGenerator(
        ProviderSettings providerSettings,
        HttpClient? httpClient);
}
