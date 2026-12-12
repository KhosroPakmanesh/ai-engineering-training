using System.Text.Json;
using Xunit;

namespace HybridLlmEvaluation;

public sealed class ReportWriterTests
{
    // A skipped run still has a reproducible timestamp, status, and request plan.
    [Fact]
    public async Task Writes_one_complete_timestamped_json_report()
    {
        // Arrange
        using var temporaryRunFolder = new TemporaryRunFolder();
        var runDateTimeOffset = new DateTimeOffset(
            2026,
            1,
            2,
            3,
            4,
            5,
            TimeSpan.Zero);
        var evaluationReport = new EvaluationReport(
            RunDateTimeOffset: runDateTimeOffset,
            RunModels: null,
            RunFingerprints: new RunFingerprints(
                "calibration-hash",
                "golden-hash",
                "prompts-hash"),
            CalibrationStatusString: "Skipped.",
            BenchmarkStatusString: "Skipped.",
            CalibrationObservations: [],
            CalibrationSummary: null,
            BenchmarkPairs: [],
            ReleaseDecision: new ReleaseDecision(
                ReleaseOutcome.HumanReviewRequired,
                ["Benchmark declined."]),
            RequestTotals:
            [
                new RequestTotals(
                    RequestStage.Calibration,
                    16,
                    48,
                    0,
                    0)
            ]);

        // Act
        string reportPathString = await ReportWriter.WriteAsync(
            temporaryRunFolder.FolderString,
            evaluationReport);

        // Assert
        Assert.Equal(
            "hybrid-evaluation-20260102-030405-0000000.json",
            Path.GetFileName(reportPathString));
        Assert.Empty(Directory.GetFiles(
            temporaryRunFolder.FolderString,
            "*.tmp"));
        using JsonDocument reportJsonDocument = JsonDocument.Parse(await File.ReadAllTextAsync(reportPathString));
        Assert.Equal(
            "humanReviewRequired",
            reportJsonDocument.RootElement.GetProperty("releaseDecision").GetProperty("releaseOutcome").GetString());
        Assert.Equal(
            0,
            reportJsonDocument.RootElement.GetProperty("requestTotals")[0].GetProperty("httpAttemptCountInt").GetInt32());
        Assert.Equal(
            "golden-hash",
            reportJsonDocument.RootElement.GetProperty("runFingerprints").GetProperty("goldenDatasetSha256String").GetString());
    }
}
