namespace HybridLlmEvaluation;

internal sealed class TemporaryRunFolder : IDisposable
{
    private readonly DirectoryInfo _directoryInfo = Directory.CreateTempSubdirectory("hybrid-evaluation-");

    public string FolderString => _directoryInfo.FullName;

    // Mirror the application's copied inputs and use a fake key for the injected transport.
    public TemporaryRunFolder()
    {
        foreach (string subfolderString in new[] { "SampleData", "Prompts" })
        {
            string targetFolderString = Path.Combine(
                FolderString,
                subfolderString);
            Directory.CreateDirectory(targetFolderString);
            foreach (string fileString in Directory.EnumerateFiles(Path.Combine(
                AppContext.BaseDirectory,
                subfolderString)))
            {
                File.Copy(
                    fileString,
                    Path.Combine(
                        targetFolderString,
                        Path.GetFileName(fileString)));
            }
        }

        File.WriteAllText(
            Path.Combine(
                FolderString,
                ".env"),
            """
            OPENROUTER_API_KEY=fixture-private-key
            OPENROUTER_MODEL=test/baseline
            OPENROUTER_COMPARISON_MODEL=test/candidate
            OPENROUTER_JUDGE_MODEL=test/judge
            """);
    }

    // Delete only the directory allocated for this test.
    public void Dispose()
    {
        string temporaryRootString = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
        if (_directoryInfo.Parent?.FullName == temporaryRootString &&
            _directoryInfo.Name.StartsWith(
                "hybrid-evaluation-",
                StringComparison.Ordinal))
        {
            _directoryInfo.Delete(recursive: true);
        }
    }
}
