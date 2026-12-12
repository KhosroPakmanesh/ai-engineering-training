using Xunit;

public class ProviderConfigurationTests
{
    // Calibration needs its own model and can run without baseline or candidate settings.
    [Theory]
    [InlineData(
        "openrouter",
        "OPENROUTER")]
    [InlineData(
        "gemini",
        "GEMINI")]
    [InlineData(
        "groq",
        "GROQ")]
    public void Calibration_reads_only_the_selected_provider_judge(
        string providerString,
        string prefixString)
    {
        // Arrange
        ProviderConfiguration providerConfiguration = SettingsReader.ParseSettings(
            [
                $"AI_PROVIDER={providerString}",
                $"{prefixString}_API_KEY=fixture-key",
                $"{prefixString}_JUDGE_MODEL=judge-model"
            ]);

        // Act
        ProviderSettings judgeProviderSettings = providerConfiguration.GetJudgeSettings();

        // Assert
        Assert.Equal(
            "judge-model",
            judgeProviderSettings.ModelString);
        Assert.Equal(
            "fixture-key",
            judgeProviderSettings.KeyString);
    }

    // A configured chat model cannot silently substitute for an unconfigured judge.
    [Fact]
    public void Judge_role_requires_its_own_model_setting()
    {
        // Arrange
        ProviderConfiguration providerConfiguration = SettingsReader.ParseSettings(
            [
                "OPENROUTER_API_KEY=fixture-key",
                "OPENROUTER_MODEL=baseline",
                "OPENROUTER_COMPARISON_MODEL=candidate"
            ]);

        // Act
        // Assert
        InvalidOperationException invalidOperationException = Assert.Throws<InvalidOperationException>(
            providerConfiguration.GetJudgeSettings);
        Assert.Contains(
            "OPENROUTER_JUDGE_MODEL",
            invalidOperationException.Message);
    }

    // Each role can resolve its own model from the same provider, key, and endpoint.
    [Theory]
    [InlineData(
        "openrouter",
        "OPENROUTER")]
    [InlineData(
        "gemini",
        "GEMINI")]
    public void Model_roles_share_one_settings_snapshot(
        string providerString,
        string prefixString)
    {
        // Arrange
        ProviderConfiguration providerConfiguration = SettingsReader.ParseSettings(
            [
                $"AI_PROVIDER={providerString}",
                $"{prefixString}_API_KEY=test-key",
                $"{prefixString}_MODEL=current-model",
                $"{prefixString}_COMPARISON_MODEL=candidate-model",
                $"{prefixString}_JUDGE_MODEL=judge-model",
                $"{prefixString}_EMBEDDING_MODEL=embedding-model"
            ]);

        // Act
        (ProviderSettings baselineProviderSettings, ProviderSettings candidateProviderSettings) =
            providerConfiguration.GetComparisonSettings();
        ProviderSettings judgeProviderSettings = providerConfiguration.GetJudgeSettings();
        ProviderSettings embeddingProviderSettings = providerConfiguration.GetEmbeddingSettings();

        // Assert
        Assert.Equal(
            "current-model",
            baselineProviderSettings.ModelString);
        Assert.Equal(
            baselineProviderSettings with
            {
                ModelString = "candidate-model"
            },
            candidateProviderSettings);
        Assert.Equal(
            baselineProviderSettings with
            {
                ModelString = "judge-model"
            },
            judgeProviderSettings);
        Assert.Equal(
            baselineProviderSettings with
            {
                ModelString = "embedding-model"
            },
            embeddingProviderSettings);
    }

    // Chat roles share the Groq base URL and key while embeddings use Gemini's connection.
    [Fact]
    public void Groq_resolves_chat_and_embedding_roles_from_one_snapshot()
    {
        // Arrange
        ProviderConfiguration providerConfiguration = SettingsReader.ParseSettings(
            [
                "AI_PROVIDER=groq",
                "GROQ_API_KEY=groq-test-key",
                "GROQ_BASE_URL=https://proxy.example.invalid/openai/v1/",
                "GROQ_MODEL=qwen/qwen3.8-27b",
                "GROQ_COMPARISON_MODEL=openai/gpt-oss-20b",
                "GROQ_JUDGE_MODEL=openai/gpt-oss-120b",
                "GEMINI_API_KEY=gemini-test-key",
                "GEMINI_EMBEDDING_MODEL=gemini-embedding-001"
            ]);

        // Act
        (ProviderSettings baselineProviderSettings, ProviderSettings candidateProviderSettings) =
            providerConfiguration.GetComparisonSettings();
        ProviderSettings judgeProviderSettings = providerConfiguration.GetJudgeSettings();
        ProviderSettings embeddingProviderSettings = providerConfiguration.GetEmbeddingSettings();

        // Assert
        Assert.Equal(
            new ProviderSettings(
                "Groq",
                "groq-test-key",
                "qwen/qwen3.8-27b",
                new Uri("https://proxy.example.invalid/openai/v1/")),
            baselineProviderSettings);
        Assert.Equal(
            baselineProviderSettings with
            {
                ModelString = "openai/gpt-oss-20b"
            },
            candidateProviderSettings);
        Assert.Equal(
            baselineProviderSettings with
            {
                ModelString = "openai/gpt-oss-120b"
            },
            judgeProviderSettings);
        Assert.Equal(
            new ProviderSettings(
                "Gemini",
                "gemini-test-key",
                "gemini-embedding-001",
                new Uri("https://generativelanguage.googleapis.com/v1beta/openai/")),
            embeddingProviderSettings);
    }

    // The base URL is checked when a Groq chat role needs it. Gemini still serves embeddings.
    [Theory]
    [InlineData("/openai/v1")]
    [InlineData("http://api.groq.com/openai/v1")]
    public void Invalid_groq_base_url_only_blocks_groq_roles(string baseUrlString)
    {
        // Arrange
        ProviderConfiguration providerConfiguration = SettingsReader.ParseSettings(
            [
                "AI_PROVIDER=groq",
                "GROQ_API_KEY=groq-test-key",
                "GROQ_MODEL=chat-model",
                $"GROQ_BASE_URL={baseUrlString}",
                "GEMINI_API_KEY=gemini-test-key",
                "GEMINI_EMBEDDING_MODEL=gemini-embedding-001"
            ]);

        // Act
        ProviderSettings embeddingProviderSettings = providerConfiguration.GetEmbeddingSettings();

        // Assert
        Assert.Equal(
            "Gemini",
            embeddingProviderSettings.NameString);
        InvalidOperationException invalidOperationException = Assert.Throws<InvalidOperationException>(
            providerConfiguration.GetChatSettings);
        Assert.Contains(
            "GROQ_BASE_URL",
            invalidOperationException.Message);
    }

    // The example Gemini key cannot be sent in an embedding request when Groq is selected.
    [Fact]
    public void Groq_embeddings_require_a_gemini_key()
    {
        // Arrange
        ProviderConfiguration providerConfiguration = SettingsReader.ParseSettings(
            [
                "AI_PROVIDER=groq",
                "GROQ_API_KEY=groq-test-key",
                "GROQ_MODEL=chat-model",
                "GEMINI_API_KEY=your_gemini_api_key",
                "GEMINI_EMBEDDING_MODEL=gemini-embedding-001"
            ]);

        // Act
        ProviderSettings chatProviderSettings = providerConfiguration.GetChatSettings();

        // Assert
        Assert.Equal(
            "Groq",
            chatProviderSettings.NameString);
        InvalidOperationException invalidOperationException = Assert.Throws<InvalidOperationException>(
            providerConfiguration.GetEmbeddingSettings);
        Assert.Contains(
            "GEMINI_API_KEY",
            invalidOperationException.Message);
    }

    // A bad candidate should block the benchmark while leaving regular chat runs usable.
    [Theory]
    [InlineData(" ")]
    [InlineData("current-model")]
    [InlineData("your-model-id")]
    public void Invalid_candidate_only_blocks_the_comparison(string candidateModelString)
    {
        // Arrange
        List<string> lineStrings =
        [
            "OPENROUTER_API_KEY=test-key",
            "OPENROUTER_MODEL=current-model",
            $"OPENROUTER_COMPARISON_MODEL={candidateModelString}"
        ];
        ProviderConfiguration providerConfiguration = SettingsReader.ParseSettings(lineStrings);

        // Act
        // Assert
        InvalidOperationException invalidOperationException = Assert.Throws<InvalidOperationException>(() =>
            providerConfiguration.GetComparisonSettings());
        Assert.Contains(
            "OPENROUTER_COMPARISON_MODEL",
            invalidOperationException.Message);
        Assert.Equal(
            "current-model",
            providerConfiguration.GetChatSettings().ModelString);
    }

    // Embedding configuration must not require, replace, or change the existing chat model.
    [Theory]
    [InlineData(
        "openrouter",
        "OPENROUTER")]
    [InlineData(
        "gemini",
        "GEMINI")]
    public void Embeddings_use_only_the_selected_embedding_model(
        string providerString,
        string prefixString)
    {
        // Arrange
        ProviderConfiguration providerConfiguration = SettingsReader.ParseSettings(
            [
                $"AI_PROVIDER={providerString}",
                $"{prefixString}_API_KEY=test-key",
                $"{prefixString}_EMBEDDING_MODEL=embedding-model"
            ]);

        // Act
        ProviderSettings providerSettings = providerConfiguration.GetEmbeddingSettings();

        // Assert
        Assert.Equal(
            "embedding-model",
            providerSettings.ModelString);
        Assert.Equal(
            "test-key",
            providerSettings.KeyString);
    }

    // A chat model is never silently used as an embedding model.
    [Theory]
    [InlineData(
        "openrouter",
        "OPENROUTER")]
    [InlineData(
        "gemini",
        "GEMINI")]
    public void Missing_embedding_model_is_rejected_without_affecting_chat_settings(
        string providerString,
        string prefixString)
    {
        // Arrange
        List<string> lineStrings =
        [
            $"AI_PROVIDER={providerString}",
            $"{prefixString}_API_KEY=test-key",
            $"{prefixString}_MODEL=chat-model"
        ];
        ProviderConfiguration providerConfiguration = SettingsReader.ParseSettings(lineStrings);

        // Act
        Assert.Equal(
            "chat-model",
            providerConfiguration.GetChatSettings().ModelString);

        // Assert
        InvalidOperationException errorInvalidOperationException = Assert.Throws<InvalidOperationException>(
            providerConfiguration.GetEmbeddingSettings);
        Assert.Contains(
            $"{prefixString}_EMBEDDING_MODEL",
            errorInvalidOperationException.Message);
    }

    // Only the selected provider needs a real key and model; unused example values are allowed.
    [Theory]
    [InlineData(
        "openrouter",
        "OPENROUTER",
        "GEMINI")]
    [InlineData(
        "gemini",
        "GEMINI",
        "OPENROUTER")]
    public void Only_selected_provider_requires_credentials(
        string providerString,
        string selectedString,
        string unusedString)
    {
        // Arrange
        ProviderConfiguration providerConfiguration = SettingsReader.ParseSettings(
        [
            $"AI_PROVIDER={providerString}",
            $"{selectedString}_API_KEY=test-key",
            $"{selectedString}_MODEL=test-model",
            $"{unusedString}_API_KEY=your-key",
            $"{unusedString}_MODEL=your-model-id"
        ]);

        // Act
        ProviderSettings providerSettings = providerConfiguration.GetChatSettings();

        // Assert
        Assert.Equal(
            "test-key",
            providerSettings.KeyString);
        Assert.Equal(
            "test-model",
            providerSettings.ModelString);
    }

    // Reject missing or example keys and model names before making a paid request.
    [Theory]
    [InlineData(
        "openrouter",
        "OPENROUTER")]
    [InlineData(
        "gemini",
        "GEMINI")]
    public void Settings_reject_missing_values_and_placeholders(
        string providerString,
        string prefixString)
    {
        // Arrange
        string[][] invalidSettingsStringArrays =
        [
            [],
            [$"{prefixString}_API_KEY=test-key"],
            [$"{prefixString}_API_KEY=your-key", $"{prefixString}_MODEL=test-model"],
            [$"{prefixString}_API_KEY=test-key", $"{prefixString}_MODEL=your-model-id"],
            [$"{prefixString}_API_KEY=test-key", $"{prefixString}_MODEL=your-model"],
            [$"{prefixString}_API_KEY= ", $"{prefixString}_MODEL=test-model"],
            [$"{prefixString}_API_KEY=test-key", $"{prefixString}_MODEL= "]
        ];

        // Act
        // Assert
        foreach (string[] lineStrings in invalidSettingsStringArrays)
        {
            ProviderConfiguration providerConfiguration = SettingsReader.ParseSettings([$"AI_PROVIDER={providerString}", .. lineStrings]);
            InvalidOperationException errorInvalidOperationException = Assert.Throws<InvalidOperationException>(
                providerConfiguration.GetChatSettings);
            Assert.Contains(
                $"{prefixString}_API_KEY",
                errorInvalidOperationException.Message);
            Assert.Contains(
                $"{prefixString}_MODEL",
                errorInvalidOperationException.Message);
        }
    }
}
