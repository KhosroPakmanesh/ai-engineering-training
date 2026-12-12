using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace HybridLlmEvaluation;

public sealed class ProgramTests
{
    // This is the complete approved path through the native agent and both judge rubrics.
    [Fact]
    public async Task Complete_comparison_keeps_both_models_controlled_and_writes_the_report()
    {
        // Arrange
        using var temporaryRunFolder = new TemporaryRunFolder();
        string calibrationPathString = Path.Combine(
            temporaryRunFolder.FolderString,
            "SampleData",
            "CalibrationCases.json");
        JsonArray calibrationJsonArray = JsonNode.Parse(await File.ReadAllTextAsync(calibrationPathString))!.AsArray();
        calibrationJsonArray[0]!["review"]!["notes"] = "PRIVATE-NOTES-CODE";
        calibrationJsonArray[0]!["case"]!["referenceAnswer"] = "Elin earned Azure Administrator Associate. PRIVATE-ANSWER-KEY";
        await File.WriteAllTextAsync(
            calibrationPathString,
            calibrationJsonArray.ToJsonString());
        using var confirmationStringReader = new StringReader("BENCHMARK\nRUN\nRUN\n");
        using var hybridHttpMessageHandler = new HybridHttpMessageHandler(RespondToFullRun);

        // Act
        EvaluationReport evaluationReport = await Program.RunAsync(
            temporaryRunFolder.FolderString,
            confirmationStringReader,
            hybridHttpMessageHandler);

        // Assert
        Assert.Equal(
            ReleaseOutcome.Pass,
            evaluationReport.ReleaseDecision.ReleaseOutcome);
        Assert.True(evaluationReport.CalibrationSummary!.PassedBool);
        Assert.Equal(
            44,
            hybridHttpMessageHandler.RequestBodyStrings.Count);
        Assert.Equal(
            new[] { 16, 12, 16 },
            evaluationReport.RequestTotals.Select(requestTotals => requestTotals.HttpAttemptCountInt));
        Assert.Equal(
            new[] { 16, 12, 16 },
            evaluationReport.RequestTotals.Select(requestTotals => requestTotals.ModelCallCountInt));
        Assert.All(
            hybridHttpMessageHandler.RequestBodyStrings,
            bodyString =>
            {
                Assert.DoesNotContain(
                    "PRIVATE-NOTES-CODE",
                    bodyString);
                Assert.DoesNotContain(
                    "PRIVATE-ANSWER-KEY",
                    bodyString);
            });

        for (int pairIndexInt = 0; pairIndexInt < evaluationReport.BenchmarkPairs.Count; pairIndexInt++)
        {
            BenchmarkPair benchmarkPair = evaluationReport.BenchmarkPairs[pairIndexInt];
            JsonObject baselineJsonObject = JsonNode.Parse(hybridHttpMessageHandler.RequestBodyStrings[16 + pairIndexInt * 2])!
                .AsObject();
            JsonObject candidateJsonObject = JsonNode.Parse(hybridHttpMessageHandler.RequestBodyStrings[17 + pairIndexInt * 2])!
                .AsObject();
            Assert.Equal(
                "test/baseline",
                baselineJsonObject["model"]!.GetValue<string>());
            Assert.Equal(
                "test/candidate",
                candidateJsonObject["model"]!.GetValue<string>());
            baselineJsonObject.Remove("model");
            candidateJsonObject.Remove("model");
            Assert.True(JsonNode.DeepEquals(
                baselineJsonObject,
                candidateJsonObject));
            Assert.Equal(
                2,
                baselineJsonObject["messages"]!.AsArray().Count);
            Assert.Contains(
                benchmarkPair.CandidateAnswerEvaluation.EvaluationCase.QuestionString,
                baselineJsonObject["messages"]![1]!["content"]!.GetValue<string>());
            Assert.NotNull(baselineJsonObject["response_format"]);
            Assert.Equal(
                30,
                benchmarkPair.CandidateAnswerEvaluation.GenerationRequestResult!.TotalTokenCountLong);
            Assert.Equal(
                benchmarkPair.BaselineAnswerEvaluation.GenerationRequestResult!.PromptSha256String,
                benchmarkPair.CandidateAnswerEvaluation.GenerationRequestResult.PromptSha256String);
        }

        string reportPathString = Assert.Single(Directory.GetFiles(
            temporaryRunFolder.FolderString,
            "hybrid-evaluation-*.json"));
        string reportJsonString = await File.ReadAllTextAsync(reportPathString);
        using JsonDocument reportJsonDocument = JsonDocument.Parse(reportJsonString);
        JsonElement reportJsonElement = reportJsonDocument.RootElement;
        Assert.Equal(
            1,
            reportJsonElement.GetProperty("formatVersion").GetInt32());
        Assert.StartsWith(
            "11.1.0",
            reportJsonElement.GetProperty("settings").GetProperty("qualityEvaluatorVersion").GetString());
        Assert.Equal(
            64,
            reportJsonElement.GetProperty("runFingerprints").GetProperty("generationPromptsSha256String").GetString()!.Length);
        Assert.Equal(
            8,
            reportJsonElement.GetProperty("calibrationObservations").GetArrayLength());
        Assert.Equal(
            6,
            reportJsonElement.GetProperty("benchmarkPairs").GetArrayLength());
        Assert.DoesNotContain(
            "fixture-private-key",
            reportJsonString);
        Assert.Contains(
            "PRIVATE-NOTES-CODE",
            reportJsonString);
        Assert.Contains(
            "PRIVATE-ANSWER-KEY",
            reportJsonString);
    }

    // A bad rubric result must not trigger the planned generation calls.
    [Fact]
    public async Task Failed_calibration_skips_the_live_benchmark()
    {
        // Arrange
        using var temporaryRunFolder = new TemporaryRunFolder();
        using var confirmationStringReader = new StringReader("BENCHMARK\nRUN\nRUN\n");
        using var hybridHttpMessageHandler = new HybridHttpMessageHandler((
            indexInt,
            bodyString) =>
            HybridHttpMessageHandler.Reply("<S2>5</S2>"));

        // Act
        EvaluationReport evaluationReport = await Program.RunAsync(
            temporaryRunFolder.FolderString,
            confirmationStringReader,
            hybridHttpMessageHandler);

        // Assert
        Assert.Equal(
            16,
            hybridHttpMessageHandler.RequestBodyStrings.Count);
        Assert.Empty(evaluationReport.BenchmarkPairs);
        Assert.Contains(
            evaluationReport.CalibrationSummary!.CalibrationDisagreements,
            calibrationDisagreement => calibrationDisagreement.SeriousOverratingBool);
        Assert.Equal(
            ReleaseOutcome.HumanReviewRequired,
            evaluationReport.ReleaseDecision.ReleaseOutcome);
    }

    // Check that selecting Groq applies the pacing interval before each HTTP attempt.
    [Fact]
    public async Task Groq_judge_starts_calibration_attempts_sixteen_seconds_apart()
    {
        // Arrange
        using var temporaryRunFolder = new TemporaryRunFolder();
        await File.WriteAllTextAsync(
            Path.Combine(
                temporaryRunFolder.FolderString,
                ".env"),
            """
            AI_PROVIDER=groq
            GROQ_API_KEY=fixture-private-key
            GROQ_JUDGE_MODEL=openai/gpt-oss-120b
            """);
        using var confirmationStringReader = new StringReader("CALIBRATE\nRUN\n");
        using var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var manualTimeProvider = new ManualTimeProvider();
        List<long> attemptTimestampLongs = [];
        using var hybridHttpMessageHandler = new HybridHttpMessageHandler((
            indexInt,
            bodyString) =>
        {
            attemptTimestampLongs.Add(manualTimeProvider.GetTimestamp());
            return RespondToFullRun(
                indexInt,
                bodyString);
        });

        // Act
        Task<EvaluationReport> evaluationReportTask = Program.RunAsync(
            temporaryRunFolder.FolderString,
            confirmationStringReader,
            hybridHttpMessageHandler,
            cancellationTokenSource.Token,
            manualTimeProvider);
        for (int waitIndexInt = 0; waitIndexInt < 15; waitIndexInt++)
        {
            (_, Action advanceAction) = await manualTimeProvider.ReadDelayAsync(cancellationTokenSource.Token);
            advanceAction();
        }

        await evaluationReportTask;

        // Assert
        Assert.Equal(
            Enumerable.Range(
                    0,
                    16)
                .Select(indexInt => TimeSpan.FromSeconds(indexInt * 16).Ticks),
            attemptTimestampLongs);
    }

    // Declining after seeing the request plan costs zero calls.
    [Fact]
    public async Task Declined_confirmation_sends_no_http_requests()
    {
        // Arrange
        using var temporaryRunFolder = new TemporaryRunFolder();
        using var confirmationStringReader = new StringReader("BENCHMARK\n\n");
        using var hybridHttpMessageHandler = new HybridHttpMessageHandler(RespondToFullRun);

        // Act
        EvaluationReport evaluationReport = await Program.RunAsync(
            temporaryRunFolder.FolderString,
            confirmationStringReader,
            hybridHttpMessageHandler);

        // Assert
        Assert.Empty(hybridHttpMessageHandler.RequestBodyStrings);
        Assert.Null(evaluationReport.CalibrationSummary);
        Assert.Equal(
            ReleaseOutcome.HumanReviewRequired,
            evaluationReport.ReleaseDecision.ReleaseOutcome);
    }

    // Permission to calibrate does not also authorize the live model calls.
    [Fact]
    public async Task Live_requests_require_a_second_confirmation()
    {
        // Arrange
        using var temporaryRunFolder = new TemporaryRunFolder();
        using var confirmationStringReader = new StringReader("BENCHMARK\nRUN\n\n");
        using var hybridHttpMessageHandler = new HybridHttpMessageHandler(RespondToFullRun);

        // Act
        EvaluationReport evaluationReport = await Program.RunAsync(
            temporaryRunFolder.FolderString,
            confirmationStringReader,
            hybridHttpMessageHandler);

        // Assert
        Assert.True(evaluationReport.CalibrationSummary!.PassedBool);
        Assert.Empty(evaluationReport.BenchmarkPairs);
        Assert.Equal(
            16,
            hybridHttpMessageHandler.RequestBodyStrings.Count);
        Assert.Contains(
            "declined",
            evaluationReport.BenchmarkStatusString);
    }

    // A selected benchmark validates both answer models before sending judge calls.
    [Fact]
    public async Task Missing_candidate_settings_prevent_calibration_for_a_benchmark()
    {
        // Arrange
        using var temporaryRunFolder = new TemporaryRunFolder();
        await File.WriteAllTextAsync(
            Path.Combine(
                temporaryRunFolder.FolderString,
                ".env"),
            """
            AI_PROVIDER=openrouter
            OPENROUTER_API_KEY=fixture-private-key
            OPENROUTER_MODEL=test/baseline
            OPENROUTER_JUDGE_MODEL=test/judge
            """);
        using var confirmationStringReader = new StringReader("BENCHMARK\nRUN\nRUN\n");
        using var hybridHttpMessageHandler = new HybridHttpMessageHandler(RespondToFullRun);

        // Act
        // Assert
        InvalidOperationException invalidOperationException = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Program.RunAsync(
                temporaryRunFolder.FolderString,
                confirmationStringReader,
                hybridHttpMessageHandler));
        Assert.Contains(
            "OPENROUTER_COMPARISON_MODEL",
            invalidOperationException.Message);
        Assert.Empty(hybridHttpMessageHandler.RequestBodyStrings);
    }

    // The full golden dataset is required even if only calibration was selected.
    [Fact]
    public async Task Invalid_golden_fixture_prevents_all_remote_work()
    {
        // Arrange
        using var temporaryRunFolder = new TemporaryRunFolder();
        await File.WriteAllTextAsync(
            Path.Combine(
                temporaryRunFolder.FolderString,
                "SampleData",
                "GoldenCases.json"),
            "[]");
        using var confirmationStringReader = new StringReader("CALIBRATE\nRUN\n");
        using var hybridHttpMessageHandler = new HybridHttpMessageHandler(RespondToFullRun);

        // Act
        // Assert
        InvalidDataException invalidDataException = await Assert.ThrowsAsync<InvalidDataException>(() => Program.RunAsync(
            temporaryRunFolder.FolderString,
            confirmationStringReader,
            hybridHttpMessageHandler));
        Assert.Contains(
            "GoldenCases",
            invalidDataException.Message);
        Assert.Empty(hybridHttpMessageHandler.RequestBodyStrings);
    }

    // One rejected model request leaves its paired answer and later cases in the report.
    [Fact]
    public async Task A_failed_generation_is_isolated_and_requires_review()
    {
        // Arrange
        using var temporaryRunFolder = new TemporaryRunFolder();
        using var confirmationStringReader = new StringReader("BENCHMARK\nRUN\nRUN\n");
        using var hybridHttpMessageHandler = new HybridHttpMessageHandler((
            indexInt,
            bodyString) =>
            indexInt == 17
                ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
                {
                    Content = new StringContent("The provider rejected fixture-private-key.")
                }
                : RespondToFullRun(
                    indexInt,
                    bodyString));

        // Act
        EvaluationReport evaluationReport = await Program.RunAsync(
            temporaryRunFolder.FolderString,
            confirmationStringReader,
            hybridHttpMessageHandler);

        // Assert
        Assert.Equal(
            ReleaseOutcome.HumanReviewRequired,
            evaluationReport.ReleaseDecision.ReleaseOutcome);
        Assert.Equal(
            6,
            evaluationReport.BenchmarkPairs.Count);
        AnswerEvaluation failedAnswerEvaluation = evaluationReport.BenchmarkPairs[0].CandidateAnswerEvaluation;
        RequestResult requestResult = failedAnswerEvaluation.GenerationRequestResult!;
        Assert.Equal(
            RequestStatus.RequestFailed,
            requestResult.RequestStatus);
        Assert.DoesNotContain(
            "fixture-private-key",
            requestResult.ErrorString);
        Assert.Equal(
            RatingStatus.Skipped,
            failedAnswerEvaluation.GroundednessJudgeRating.RatingStatus);
        Assert.Equal(
            RatingStatus.Valid,
            evaluationReport.BenchmarkPairs[0].BaselineAnswerEvaluation.GroundednessJudgeRating.RatingStatus);
        Assert.Equal(
            42,
            hybridHttpMessageHandler.RequestBodyStrings.Count);
    }

    // Use fixed canned judgments and answers independent of application scoring.
    private static HttpResponseMessage RespondToFullRun(
        int indexInt,
        string bodyString)
    {
        if (indexInt < 16)
        {
            int[] ratingInts = [5, 5, 5, 5, 1, 5, 5, 5, 1, 2, 5, 2, 3, 5, 1, 5];
            return HybridHttpMessageHandler.Reply($"<S1>Reviewed fixture.</S1><S2>{ratingInts[indexInt]}</S2>");
        }

        if (indexInt < 28)
        {
            string answerString = ((indexInt - 16) / 2) switch
            {
                0 => """{"answer":"Azure Administrator Associate","quote":"Elin completed the Azure Administrator Associate certification in March 2024."}""",
                1 => """{"answer":"May 2022","quote":"Nia started her role at Cedar Instruments in May 2022."}""",
                2 => """{"answer":"Elin trained Luca.","quote":"Elin trained Luca on the deployment process during his first week."}""",
                3 => """{"answer":"Tari wrote a runbook and added a latency alert.","quote":"Tari wrote a runbook and added a latency alert after the inventory outage."}""",
                _ => """{"answer":null,"quote":null}"""
            };
            return HybridHttpMessageHandler.Reply(answerString);
        }

        return HybridHttpMessageHandler.Reply("<S1>The reply addresses the fixture.</S1><S2>5</S2>");
    }
}
