using Xunit;

public class SettingsReaderTests
{
    // Comments, quotes, and spaces around settings must not change their values.
    [Fact]
    public void Settings_accept_comments_quotes_and_equals_in_values()
    {
        // Act
        ProviderSettings providerSettings = SettingsReader.ParseSettings(
        [
            "# Local settings",
            "",
            " OPENROUTER_API_KEY = 'test-key=value' ",
            "OPENROUTER_MODEL=\"vendor/model\""
        ]).GetChatSettings();

        // Assert
        Assert.Equal(
            "test-key=value",
            providerSettings.KeyString);
        Assert.Equal(
            "vendor/model",
            providerSettings.ModelString);
        Assert.Equal(
            "OpenRouter",
            providerSettings.NameString);
        Assert.Equal(
            new Uri("https://openrouter.ai/api/v1"),
            providerSettings.EndpointUri);
    }

    // Reject an unknown provider name even if another provider has a valid key.
    [Theory]
    [InlineData("")]
    [InlineData("unknown")]
    public void Settings_reject_unsupported_provider_even_with_valid_credentials(string providerString)
    {
        // Act
        // Assert
        Assert.Throws<InvalidOperationException>(() => SettingsReader.ParseSettings(
        [
            $"AI_PROVIDER={providerString}",
            "OPENROUTER_API_KEY=test-key",
            "OPENROUTER_MODEL=vendor/model"
        ]));
    }
}
