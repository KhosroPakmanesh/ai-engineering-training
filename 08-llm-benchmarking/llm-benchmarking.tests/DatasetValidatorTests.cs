using System.Text.Json;
using LlmBenchmarking;
using Xunit;

public sealed class DatasetValidatorTests
{
    // The complete sample includes both supported and deliberately missing answers.
    [Fact]
    public async Task Shipped_cases_are_ready_for_a_twenty_case_run()
    {
        // Arrange
        string datasetJsonString = await File.ReadAllTextAsync(Path.Combine(
            AppContext.BaseDirectory,
            "SampleData",
            "GoldenCases.json"));
        List<BenchmarkCase> benchmarkCases = JsonSerializer.Deserialize<List<BenchmarkCase>>(datasetJsonString)!;

        // Act
        DatasetValidator.Validate(benchmarkCases);

        // Assert
        Assert.Equal(20, benchmarkCases.Count);
        Assert.Contains(benchmarkCases, benchmarkCase =>
            benchmarkCase.ClosedFormBool && benchmarkCase.ExpectedAnswerString is null);
    }

    // Duplicate case IDs would make saved results impossible to pair reliably.
    [Fact]
    public void Duplicate_case_ids_are_rejected()
    {
        // Arrange
        var benchmarkCase = new BenchmarkCase(
            "case-a",
            "The source lists PostgreSQL.",
            "Which database is listed?",
            ["PostgreSQL"],
            ["MySQL"],
            true,
            "PostgreSQL");
        List<BenchmarkCase> benchmarkCases = [benchmarkCase, benchmarkCase];

        // Act
        // Assert
        InvalidDataException invalidDataException = Assert.Throws<InvalidDataException>(() =>
            DatasetValidator.Validate(benchmarkCases));
        Assert.Contains("duplicate case ID", invalidDataException.Message);
    }
}
