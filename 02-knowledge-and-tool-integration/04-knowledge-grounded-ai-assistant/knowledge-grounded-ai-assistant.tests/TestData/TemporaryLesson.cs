namespace ResumeKnowledgeAssistant.Tests.TestData;

internal sealed class TemporaryLesson : IDisposable
{
    public string FolderString
    {
        get;
    } = Path.Combine(
        Path.GetTempPath(),
        $"knowledge-grounded-assistant-{Guid.NewGuid():N}");

    // Keep each real SQLite index and server installation independent across tests.
    public TemporaryLesson()
    {
        Directory.CreateDirectory(FolderString);
        try
        {
            string sourceDirectoryString = AppContext.BaseDirectory;
            File.Copy(
                Path.Combine(
                    sourceDirectoryString,
                    "answer.schema.json"),
                Path.Combine(
                    FolderString,
                    "answer.schema.json"));
            CopyTree(
                sourceDirectoryString,
                Path.Combine(
                    "SampleData",
                    "Documents"));
            CopyTree(
                sourceDirectoryString,
                "Server");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        Directory.Delete(
            FolderString,
            recursive: true);
    }

    private void CopyTree(
        string sourceDirectoryString,
        string relativeDirectoryString)
    {
        string sourcePathString = Path.Combine(
            sourceDirectoryString,
            relativeDirectoryString);
        foreach (string sourceFileString in Directory.EnumerateFiles(
            sourcePathString,
            "*",
            SearchOption.AllDirectories))
        {
            string destinationFileString = Path.Combine(
                FolderString,
                Path.GetRelativePath(
                    sourceDirectoryString,
                    sourceFileString));
            Directory.CreateDirectory(Path.GetDirectoryName(destinationFileString)!);
            File.Copy(
                sourceFileString,
                destinationFileString);
        }
    }
}
