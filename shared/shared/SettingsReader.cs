public static class SettingsReader
{
    // Single-model lessons can resolve their usual chat or embedding settings in one call.
    public static async Task<ProviderSettings> ReadSettingsAsync(
        string folderString,
        CancellationToken cancellationToken = default,
        bool useEmbeddingModelBool = false)
    {
        ProviderConfiguration providerConfiguration = await ReadConfigurationAsync(
            folderString,
            cancellationToken);

        return useEmbeddingModelBool
            ? providerConfiguration.GetEmbeddingSettings()
            : providerConfiguration.GetChatSettings();
    }

    // The focused benchmarking lesson reads both model settings from one snapshot.
    public static async Task<(
        ProviderSettings BaselineProviderSettings,
        ProviderSettings CandidateProviderSettings)>
        ReadComparisonSettingsAsync(
            string folderString,
            CancellationToken cancellationToken = default)
    {
        ProviderConfiguration providerConfiguration = await ReadConfigurationAsync(
            folderString,
            cancellationToken);

        return providerConfiguration.GetComparisonSettings();
    }

    // Multi-model lessons can resolve the model roles they need from this one copy of the file.
    public static async Task<ProviderConfiguration> ReadConfigurationAsync(
        string folderString,
        CancellationToken cancellationToken = default)
    {
        string envFileString = Path.Combine(
            folderString,
            ".env");
        if (!File.Exists(envFileString))
        {
            throw new InvalidOperationException(
                "Create shared/shared/.env from shared/shared/.env.example, " +
                "fill in the key/model, and rebuild. No requests were made.");
        }

        string[] lineStrings = await File.ReadAllLinesAsync(
            envFileString,
            cancellationToken);

        return ParseSettings(lineStrings);
    }

    // Parse the file once and use the registered strategy to select the provider.
    public static ProviderConfiguration ParseSettings(
        IEnumerable<string> lineStrings)
    {
        var settingStringsDictionary = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string lineString in lineStrings)
        {
            if (lineString.TrimStart().StartsWith('#'))
            {
                continue;
            }

            // A setting value can contain an equals sign.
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

        var aiClientFactory = new AiClientFactory();
        IAiProviderStrategy selectedIAiProviderStrategy = aiClientFactory.SelectProvider(
            settingStringsDictionary.GetValueOrDefault(
                "AI_PROVIDER",
                "openrouter"));
        IAiProviderStrategy embeddingIAiProviderStrategy =
            aiClientFactory.SelectProvider(selectedIAiProviderStrategy.EmbeddingProviderNameString);

        return new ProviderConfiguration(
            selectedIAiProviderStrategy,
            embeddingIAiProviderStrategy,
            settingStringsDictionary);
    }
}
