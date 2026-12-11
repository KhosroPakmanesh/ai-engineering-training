using System.Text.Json;

internal sealed class ResumeInputFolder : IDisposable
{
    private readonly DirectoryInfo directoryInfo;

    public string PathString => directoryInfo.FullName;

    // Keep edited inputs local to one test. Other tests continue to use the copied originals.
    public ResumeInputFolder(
        Resume resume,
        Requirement requirement)
    {
        directoryInfo = Directory.CreateTempSubdirectory("reliable-resume-");
        try
        {
            string sampleDataPathString = Path.Combine(
                PathString,
                "SampleData");
            Directory.CreateDirectory(sampleDataPathString);
            File.WriteAllText(
                Path.Combine(
                    sampleDataPathString,
                    "resume.json"),
                JsonSerializer.Serialize(resume));
            File.WriteAllText(
                Path.Combine(
                    sampleDataPathString,
                    "requirement.json"),
                JsonSerializer.Serialize(requirement));
            File.Copy(
                Path.Combine(
                    AppContext.BaseDirectory,
                    "profile.schema.json"),
                Path.Combine(
                    PathString,
                    "profile.schema.json"));
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    // Remove only the sandbox inputs created for this test.
    public void Dispose()
    {
        string sampleDataPathString = Path.Combine(
            PathString,
            "SampleData");
        if (Directory.Exists(sampleDataPathString))
        {
            File.Delete(Path.Combine(
                sampleDataPathString,
                "resume.json"));
            File.Delete(Path.Combine(
                sampleDataPathString,
                "requirement.json"));
            Directory.Delete(sampleDataPathString);
        }

        File.Delete(Path.Combine(
            PathString,
            "profile.schema.json"));
        directoryInfo.Delete();
    }
}
