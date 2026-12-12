using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI.Evaluation.NLP;
using Microsoft.Extensions.AI.Evaluation.Quality;

namespace HybridLlmEvaluation;

public static class ReportWriter
{
    // Write only report records and settings that are safe to share with the learner.
    public static async Task<string> WriteAsync(
        string folderString,
        EvaluationReport evaluationReport,
        CancellationToken cancellationToken = default)
    {
        string reportPathString = Path.Combine(
            folderString,
            $"hybrid-evaluation-{evaluationReport.RunDateTimeOffset.UtcDateTime:yyyyMMdd-HHmmss-fffffff}.json");
        var reportJsonSerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters =
            {
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
            }
        };
        string reportJsonString = JsonSerializer.Serialize(
            new
            {
                FormatVersion = 1,
                Settings = new
                {
                    QualityEvaluatorVersion = ReadVersion(typeof(GroundednessEvaluator)),
                    TextSimilarityEvaluatorVersion = ReadVersion(typeof(F1Evaluator)),
                    Groundedness = nameof(GroundednessEvaluator),
                    GroundednessContext = "Resume excerpt and answer",
                    Relevance = nameof(RelevanceEvaluator),
                    RelevanceContext = "Question and answer",
                    F1 = nameof(F1Evaluator),
                    GLEU = nameof(GLEUEvaluator),
                    GenerationTemperature = BenchmarkRequest.TemperatureFloat,
                    GenerationMaxOutputTokens = BenchmarkRequest.MaxOutputTokensInt,
                    GenerationResponseSchema = "resume_answer",
                    JudgeMaxOutputTokens = JudgeRequest.MaxOutputTokensInt,
                    JudgeRatingMinimum = 1,
                    JudgeRatingMaximum = 5,
                    JudgeThreshold = QualityGate.MinimumJudgeRatingInt,
                    CalibrationAvailabilityRequired = 1,
                    CalibrationWithinOnePointThreshold = CalibrationCalculator.MinimumWithinOnePointAgreementDouble,
                    CalibrationMeanAbsoluteErrorMaximum = CalibrationCalculator.MaximumMeanAbsoluteErrorDouble,
                    CriticalClaimOverratingThreshold = CalibrationCalculator.SeriousGroundednessRatingInt,
                    RequestDeadlineSeconds = AiClientFactory.RequestTimeoutSeconds,
                    MaxHttpRetries = AiClientFactory.MaxRetries
                },
                evaluationReport.RunDateTimeOffset,
                evaluationReport.RunModels,
                evaluationReport.RunFingerprints,
                evaluationReport.CalibrationStatusString,
                evaluationReport.BenchmarkStatusString,
                evaluationReport.CalibrationObservations,
                evaluationReport.CalibrationSummary,
                evaluationReport.BenchmarkPairs,
                evaluationReport.ReleaseDecision,
                evaluationReport.RequestTotals
            },
            reportJsonSerializerOptions);

        // Publish the final JSON only after the complete report has been written.
        string temporaryPathString = $"{reportPathString}.{Guid.NewGuid():N}.tmp";
        try
        {
            await File.WriteAllTextAsync(
                temporaryPathString,
                reportJsonString,
                cancellationToken);
            File.Move(
                temporaryPathString,
                reportPathString);
        }
        finally
        {
            File.Delete(temporaryPathString);
        }

        return reportPathString;
    }

    private static string? ReadVersion(Type evaluatorType)
    {
        return evaluatorType.Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
    }
}
