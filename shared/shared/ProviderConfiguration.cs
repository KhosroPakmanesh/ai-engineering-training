using System.Diagnostics.CodeAnalysis;

public sealed class ProviderConfiguration
{
    private readonly IAiProviderStrategy _selectedIAiProviderStrategy;
    private readonly Dictionary<string, string> _settingStringsDictionary;

    internal ProviderConfiguration(
        IAiProviderStrategy selectedIAiProviderStrategy,
        Dictionary<string, string> settingStringsDictionary)
    {
        _selectedIAiProviderStrategy = selectedIAiProviderStrategy;
        _settingStringsDictionary = settingStringsDictionary;
    }

    public ProviderSettings GetChatSettings()
    {
        return GetModelSettings($"{_selectedIAiProviderStrategy.SettingsPrefixString}_MODEL");
    }

    public ProviderSettings GetEmbeddingSettings()
    {
        return GetModelSettings($"{_selectedIAiProviderStrategy.SettingsPrefixString}_EMBEDDING_MODEL");
    }

    public ProviderSettings GetJudgeSettings()
    {
        return GetModelSettings($"{_selectedIAiProviderStrategy.SettingsPrefixString}_JUDGE_MODEL");
    }

    // Both models share one provider and key so the comparison changes only the model.
    public (ProviderSettings BaselineProviderSettings, ProviderSettings CandidateProviderSettings) GetComparisonSettings()
    {
        ProviderSettings baselineProviderSettings = GetChatSettings();

        string candidateKeyString = $"{_selectedIAiProviderStrategy.SettingsPrefixString}_COMPARISON_MODEL";
        if (!_settingStringsDictionary.TryGetValue(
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

    // Check credentials and the requested model only when the lesson needs that role.
    private ProviderSettings GetModelSettings(string modelKeyString)
    {
        string prefixString = _selectedIAiProviderStrategy.SettingsPrefixString;
        if (!_settingStringsDictionary.TryGetValue(
            $"{prefixString}_API_KEY",
            out string? keyString) || string.IsNullOrWhiteSpace(keyString) || keyString == "your-key" ||
            !_settingStringsDictionary.TryGetValue(
                modelKeyString,
                out string? modelString) || IsMissingModel(modelString))
        {
            throw new InvalidOperationException(
                $"Fill in {prefixString}_API_KEY and {modelKeyString} in shared/shared/.env, then rebuild. No requests were made.");
        }

        return new ProviderSettings(
            _selectedIAiProviderStrategy.NameString,
            keyString,
            modelString,
            _selectedIAiProviderStrategy.EndpointUri);
    }

    private static bool IsMissingModel([NotNullWhen(false)] string? modelString)
    {
        return string.IsNullOrWhiteSpace(modelString) || modelString is "your-model" or "your-model-id";
    }
}
