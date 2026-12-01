using System.Diagnostics.CodeAnalysis;

public static class SettingsReader
{
    // Read the copied settings so console runs and tests use the same configuration.
    public static async Task<ProviderSettings> ReadSettingsAsync(
        string folderString,
        CancellationToken cancellationToken = default,
        bool useEmbeddingModelBool = false)
    {
        string[] lineStrings = await ReadLinesAsync(
            folderString,
            cancellationToken);

        return ParseSettings(
            lineStrings,
            useEmbeddingModelBool);
    }

    // Both benchmark models share the provider and credentials from one settings snapshot.
    public static async Task<(ProviderSettings BaselineProviderSettings, ProviderSettings CandidateProviderSettings)>
        ReadComparisonSettingsAsync(
            string folderString,
            CancellationToken cancellationToken = default)
    {
        string[] lineStrings = await ReadLinesAsync(
            folderString,
            cancellationToken);

        return ParseComparisonSettings(lineStrings);
    }

    // Require a key and model only for the selected provider.
    public static ProviderSettings ParseSettings(
        IEnumerable<string> lineStrings,
        bool useEmbeddingModelBool = false)
    {
        Dictionary<string, string> settingStringsDictionary = ReadValues(lineStrings);

        IAiProviderStrategy selectedIAiProviderStrategy = SelectProvider(settingStringsDictionary);

        return ParseProviderSettings(
            settingStringsDictionary,
            selectedIAiProviderStrategy,
            useEmbeddingModelBool);
    }

    // An invalid candidate should prevent the baseline from starting paid work.
    internal static (ProviderSettings BaselineProviderSettings, ProviderSettings CandidateProviderSettings)
        ParseComparisonSettings(IEnumerable<string> lineStrings)
    {
        Dictionary<string, string> settingStringsDictionary = ReadValues(lineStrings);

        IAiProviderStrategy selectedIAiProviderStrategy = SelectProvider(settingStringsDictionary);
        ProviderSettings baselineProviderSettings = ParseProviderSettings(
            settingStringsDictionary,
            selectedIAiProviderStrategy,
            useEmbeddingModelBool: false);

        string candidateKeyString = $"{selectedIAiProviderStrategy.SettingsPrefixString}_COMPARISON_MODEL";
        if (!settingStringsDictionary.TryGetValue(
            candidateKeyString,
            out string? candidateModelString) || IsMissingModel(candidateModelString) ||
            string.Equals(
                candidateModelString,
                baselineProviderSettings.ModelString,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Set {candidateKeyString} to a different model in shared/shared/.env, then rebuild. No requests were made.");
        }

        ProviderSettings candidateProviderSettings = baselineProviderSettings with
        {
            ModelString = candidateModelString
        };
        return (baselineProviderSettings, candidateProviderSettings);
    }

    // Both settings readers use the file copied beside the application.
    private static async Task<string[]> ReadLinesAsync(
        string folderString,
        CancellationToken cancellationToken)
    {
        string envFileString = Path.Combine(
            folderString,
            ".env");
        if (!File.Exists(envFileString))
        {
            throw new InvalidOperationException(
                "Create shared/shared/.env from shared/shared/.env.example, fill in the key/model, and rebuild. No requests were made.");
        }

        return await File.ReadAllLinesAsync(
            envFileString,
            cancellationToken);
    }

    private static IAiProviderStrategy SelectProvider(Dictionary<string, string> settingStringsDictionary)
    {
        var aiClientFactory = new AiClientFactory();
        return aiClientFactory.SelectProvider(settingStringsDictionary.GetValueOrDefault(
            "AI_PROVIDER",
            "openrouter"));
    }

    private static ProviderSettings ParseProviderSettings(
        Dictionary<string, string> settingStringsDictionary,
        IAiProviderStrategy selectedIAiProviderStrategy,
        bool useEmbeddingModelBool)
    {
        string prefixString = selectedIAiProviderStrategy.SettingsPrefixString;
        string modelKeyString = useEmbeddingModelBool ? $"{prefixString}_EMBEDDING_MODEL" : $"{prefixString}_MODEL";

        if (!settingStringsDictionary.TryGetValue(
            $"{prefixString}_API_KEY",
            out string? keyString) || string.IsNullOrWhiteSpace(keyString) || keyString == "your-key" ||
            !settingStringsDictionary.TryGetValue(
                modelKeyString,
                out string? modelString) || IsMissingModel(modelString))
        {
            throw new InvalidOperationException(
                $"Fill in {prefixString}_API_KEY and {modelKeyString} in shared/shared/.env, then rebuild. No requests were made.");
        }

        return new(
            selectedIAiProviderStrategy.NameString,
            keyString,
            modelString,
            selectedIAiProviderStrategy.EndpointUri);
    }

    private static bool IsMissingModel([NotNullWhen(false)] string? modelString)
    {
        return string.IsNullOrWhiteSpace(modelString) || modelString is "your-model" or "your-model-id";
    }

    // Split only at the first equals sign because a setting value may contain another.
    private static Dictionary<string, string> ReadValues(IEnumerable<string> lineStrings)
    {
        var settingStringsDictionary = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string lineString in lineStrings)
        {
            if (lineString.TrimStart().StartsWith('#'))
            {
                continue;
            }

            string[] pairStrings = lineString.Split(
                '=',
                2);
            if (pairStrings.Length == 2)
            {
                settingStringsDictionary[pairStrings[0].Trim()] = pairStrings[1].Trim().Trim(
                    '"',
                    '\'');
            }
        }

        return settingStringsDictionary;
    }
}
