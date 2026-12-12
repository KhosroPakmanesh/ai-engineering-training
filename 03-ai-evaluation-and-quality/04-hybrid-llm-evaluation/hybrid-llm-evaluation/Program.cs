using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;

namespace HybridLlmEvaluation;

public static class Program
{
    // Keep console exit codes and errors at the entry point.
    public static async Task<int> Main()
    {
        try
        {
            EvaluationReport evaluationReport = await RunAsync(
                AppContext.BaseDirectory,
                Console.In);

            return evaluationReport.ReleaseDecision.ReleaseOutcome switch
            {
                ReleaseOutcome.Pass => 0,
                ReleaseOutcome.Fail => 1,
                _ => 2
            };
        }
        catch (Exception errorException)
        {
            Console.Error.WriteLine(errorException.Message);
            return 3;
        }
    }

    // Tests use the same flow with supplied input, HTTP transport, and pacing clock.
    internal static async Task<EvaluationReport> RunAsync(
        string folderString,
        TextReader confirmationTextReader,
        HttpMessageHandler? httpMessageHandler = null,
        CancellationToken cancellationToken = default,
        TimeProvider? pacingTimeProvider = null)
    {
        //------------------------------------------------------------------------//
        //                              PREPARATION                               //
        //------------------------------------------------------------------------//

        // 1. Read and validate both inputs, even when the learner only runs calibration.
        DateTimeOffset runDateTimeOffset = DateTimeOffset.UtcNow;
        string calibrationJsonString = await File.ReadAllTextAsync(
            Path.Combine(
                folderString,
                "SampleData",
                "CalibrationCases.json"),
            cancellationToken);
        string goldenJsonString = await File.ReadAllTextAsync(
            Path.Combine(
                folderString,
                "SampleData",
                "GoldenCases.json"),
            cancellationToken);
        var inputJsonSerializerOptions = new JsonSerializerOptions
        {
            AllowDuplicateProperties = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            Converters =
            {
                new JsonStringEnumConverter(
                    JsonNamingPolicy.CamelCase,
                    allowIntegerValues: false)
            }
        };
        List<CalibrationCase> calibrationCases = JsonSerializer.Deserialize<List<CalibrationCase>>(
            calibrationJsonString,
            inputJsonSerializerOptions) ?? throw new InvalidDataException("CalibrationCases.json must contain a case list.");
        List<EvaluationCase> evaluationCases = JsonSerializer.Deserialize<List<EvaluationCase>>(
            goldenJsonString,
            inputJsonSerializerOptions) ?? throw new InvalidDataException("GoldenCases.json must contain a case list.");
        DatasetValidator.Validate(
            calibrationCases,
            evaluationCases);

        // 2. Prepare every model prompt and check the same response contract for both models.
        string instructionsString = await File.ReadAllTextAsync(
            Path.Combine(
                folderString,
                "Prompts",
                "Instructions.txt"),
            cancellationToken);
        string schemaString = await File.ReadAllTextAsync(
            Path.Combine(
                folderString,
                "Prompts",
                "AnswerSchema.json"),
            cancellationToken);
        JsonElement schemaJsonElement = PromptPreparer.ReadSchema(schemaString);
        List<PreparedCase> preparedCases = PromptPreparer.Prepare(
            evaluationCases,
            instructionsString);
        var runFingerprints = new RunFingerprints(
            PromptPreparer.HashText(calibrationJsonString),
            PromptPreparer.HashText(goldenJsonString),
            PromptPreparer.HashGenerationPrompts(
                instructionsString,
                schemaJsonElement,
                preparedCases));

        // 3. Score all saved answers locally before asking the judge.
        List<CalibrationObservation> calibrationObservations = [];
        foreach (CalibrationCase calibrationCase in calibrationCases)
        {
            AnswerParseResult answerParseResult = AnswerParser.Parse(calibrationCase.RawAnswerString);
            DatasetValidator.ValidateSavedAnswer(
                calibrationCase,
                answerParseResult);
            LocalScore localScore = await LocalScorer.ScoreAsync(
                calibrationCase.EvaluationCase,
                answerParseResult.ParsedAnswer,
                cancellationToken);
            AnswerEvaluation answerEvaluation = RecordLocalChecks(
                calibrationCase.EvaluationCase,
                calibrationCase.RawAnswerString,
                null,
                answerParseResult,
                localScore);
            calibrationObservations.Add(new CalibrationObservation(
                calibrationCase.CalibrationReview,
                answerEvaluation));
        }

        // 4. Read the settings the selected scope needs and show the request plan.
        OutputPrinter.PrintIntroduction(
            calibrationCases.Count,
            evaluationCases.Count);
        string? scopeString = (await confirmationTextReader.ReadLineAsync(cancellationToken))?.Trim().ToUpperInvariant();
        bool includeBenchmarkBool = scopeString == "BENCHMARK";
        bool includeCalibrationBool = scopeString is "CALIBRATE" or "BENCHMARK";

        ProviderSettings? judgeProviderSettings = null;
        ProviderSettings? baselineProviderSettings = null;
        ProviderSettings? candidateProviderSettings = null;
        RunModels? runModels = null;
        if (includeCalibrationBool)
        {
            ProviderConfiguration providerConfiguration = await SettingsReader.ReadConfigurationAsync(
                folderString,
                cancellationToken);
            judgeProviderSettings = providerConfiguration.GetJudgeSettings();
            if (includeBenchmarkBool)
            {
                (baselineProviderSettings, candidateProviderSettings) = providerConfiguration.GetComparisonSettings();
            }

            runModels = new RunModels(
                judgeProviderSettings.NameString,
                judgeProviderSettings.ModelString,
                baselineProviderSettings?.ModelString,
                candidateProviderSettings?.ModelString);
        }

        // 5. Space HTTP attempts for models that can hit a per-minute quota during this run.
        RequestPacer? requestPacer = judgeProviderSettings?.NameString switch
        {
            "Gemini" => new RequestPacer(
                new Dictionary<string, TimeSpan>(StringComparer.Ordinal)
                {
                    ["gemini-3.5-flash-lite"] = TimeSpan.FromSeconds(5),
                    ["gemini-3.1-flash-lite"] = TimeSpan.FromSeconds(13),
                    ["gemini-3.8-flash"] = TimeSpan.FromSeconds(13)
                },
                pacingTimeProvider),
            "Groq" => new RequestPacer(
                new Dictionary<string, TimeSpan>(StringComparer.Ordinal)
                {
                    ["openai/gpt-oss-120b"] = TimeSpan.FromSeconds(16)
                },
                pacingTimeProvider),
            _ => null
        };
        int answerableCaseCountInt = evaluationCases.Count(evaluationCase =>
            evaluationCase.EvaluationCaseKind != EvaluationCaseKind.MissingInformation);
        var requestBudget = new RequestBudget(
            calibrationCases.Count,
            evaluationCases.Count,
            answerableCaseCountInt,
            judgeProviderSettings?.KeyString,
            httpMessageHandler,
            requestPacer);
        using var httpClient = new HttpClient(requestBudget)
        {
            Timeout = Timeout.InfiniteTimeSpan
        };

        //------------------------------------------------------------------------//
        //                              CALIBRATION                               //
        //------------------------------------------------------------------------//

        // 1. Create a judge client only after the learner confirms the plan.
        bool runCalibrationBool = false;
        if (runModels is not null)
        {
            OutputPrinter.PrintCalibrationPlan(
                runModels,
                requestBudget.GetTotals());
            runCalibrationBool = await ConfirmAsync(
                confirmationTextReader,
                cancellationToken);
        }

        var aiClientFactory = new AiClientFactory();
        using IChatClient? judgeIChatClient = runCalibrationBool
            ? aiClientFactory.CreateClient(
                    judgeProviderSettings!,
                    httpClient)
                .AsBuilder()
                .ConfigureOptions(chatOptions => chatOptions.MaxOutputTokens = JudgeRequest.MaxOutputTokensInt)
                .Use(
                    requestBudget.ObserveAsync,
                    null)
                .Build()
            : null;
        ChatConfiguration? chatConfiguration = judgeIChatClient is null ? null : new ChatConfiguration(judgeIChatClient);

        // 2. Evaluate every saved answer, including the deliberate contradictions.
        CalibrationSummary? calibrationSummary = null;
        if (chatConfiguration is not null)
        {
            OutputPrinter.PrintCalibrationProgress();
            for (int caseIndexInt = 0; caseIndexInt < calibrationObservations.Count; caseIndexInt++)
            {
                CalibrationObservation calibrationObservation = calibrationObservations[caseIndexInt];
                AnswerEvaluation answerEvaluation = await JudgeAnswerAsync(
                    calibrationObservation.AnswerEvaluation,
                    chatConfiguration,
                    runModels!.JudgeModelString,
                    requestBudget,
                    RequestStage.Calibration,
                    cancellationToken);
                calibrationObservations[caseIndexInt] = calibrationObservation with
                {
                    AnswerEvaluation = answerEvaluation
                };
            }

            // 3. Compare valid judge ratings with the local reviews before deciding on live work.
            calibrationSummary = CalibrationCalculator.Calculate(calibrationObservations);
        }

        OutputPrinter.PrintCalibrationResults(
            calibrationObservations,
            calibrationSummary);

        //------------------------------------------------------------------------//
        //                            LIVE BENCHMARK                              //
        //------------------------------------------------------------------------//

        // 1. Offer live work only when it was selected and calibration passed.
        string benchmarkStatusString = includeBenchmarkBool
            ? "Skipped because calibration was unavailable or failed."
            : "Skipped because a live benchmark was not selected.";
        List<BenchmarkPair> benchmarkPairs = [];
        if (baselineProviderSettings is not null && candidateProviderSettings is not null &&
            chatConfiguration is not null && calibrationSummary?.PassedBool == true)
        {
            OutputPrinter.PrintBenchmarkPlan(
                runModels!,
                requestBudget.GetTotals());

            if (await ConfirmAsync(
                confirmationTextReader,
                cancellationToken))
            {
                using IChatClient baselineIChatClient = aiClientFactory.CreateClient(
                        baselineProviderSettings,
                        httpClient)
                    .AsBuilder()
                    .Use(
                        requestBudget.ObserveAsync,
                        null)
                    .Build();
                using IChatClient candidateIChatClient = aiClientFactory.CreateClient(
                        candidateProviderSettings,
                        httpClient)
                    .AsBuilder()
                    .Use(
                        requestBudget.ObserveAsync,
                        null)
                    .Build();
                ChatClientAgent baselineChatClientAgent = BenchmarkRequest.CreateAgent(
                    baselineIChatClient,
                    instructionsString,
                    schemaJsonElement);
                ChatClientAgent candidateChatClientAgent = BenchmarkRequest.CreateAgent(
                    candidateIChatClient,
                    instructionsString,
                    schemaJsonElement);

                // 2. Ask both models each question using fresh conversations.
                List<GeneratedPair> generatedPairs = [];
                foreach (PreparedCase preparedCase in preparedCases)
                {
                    OutputPrinter.PrintGenerationProgress(preparedCase.EvaluationCase);
                    RequestResult baselineRequestResult = await BenchmarkRequest.RequestAsync(
                        baselineChatClientAgent,
                        preparedCase,
                        baselineProviderSettings.ModelString,
                        requestBudget,
                        cancellationToken);
                    RequestResult candidateRequestResult = await BenchmarkRequest.RequestAsync(
                        candidateChatClientAgent,
                        preparedCase,
                        candidateProviderSettings.ModelString,
                        requestBudget,
                        cancellationToken);
                    generatedPairs.Add(new GeneratedPair(
                        preparedCase,
                        baselineRequestResult,
                        candidateRequestResult));
                }

                // 3. Check all replies locally before spending calls on live judging.
                foreach (GeneratedPair generatedPair in generatedPairs)
                {
                    EvaluationCase evaluationCase = generatedPair.PreparedCase.EvaluationCase;
                    AnswerEvaluation baselineAnswerEvaluation = await ScoreLiveAnswerAsync(
                        evaluationCase,
                        generatedPair.BaselineRequestResult,
                        cancellationToken);
                    AnswerEvaluation candidateAnswerEvaluation = await ScoreLiveAnswerAsync(
                        evaluationCase,
                        generatedPair.CandidateRequestResult,
                        cancellationToken);
                    benchmarkPairs.Add(new BenchmarkPair(
                        baselineAnswerEvaluation,
                        candidateAnswerEvaluation));
                }

                // 4. Apply both calibrated rubrics to each eligible answer.
                OutputPrinter.PrintBenchmarkJudgingProgress();
                for (int caseIndexInt = 0; caseIndexInt < benchmarkPairs.Count; caseIndexInt++)
                {
                    BenchmarkPair benchmarkPair = benchmarkPairs[caseIndexInt];
                    AnswerEvaluation baselineAnswerEvaluation = await JudgeLiveAnswerAsync(
                        benchmarkPair.BaselineAnswerEvaluation,
                        chatConfiguration,
                        runModels!.JudgeModelString,
                        requestBudget,
                        cancellationToken);
                    AnswerEvaluation candidateAnswerEvaluation = await JudgeLiveAnswerAsync(
                        benchmarkPair.CandidateAnswerEvaluation,
                        chatConfiguration,
                        runModels!.JudgeModelString,
                        requestBudget,
                        cancellationToken);
                    benchmarkPairs[caseIndexInt] = new BenchmarkPair(
                        baselineAnswerEvaluation,
                        candidateAnswerEvaluation);
                }

                benchmarkStatusString = "Completed. Individual request and check statuses are recorded below.";
            }
            else
            {
                benchmarkStatusString = "Skipped because the learner declined live requests.";
            }
        }

        //------------------------------------------------------------------------//
        //                          DECISION AND REPORT                           //
        //------------------------------------------------------------------------//

        // 1. Decide from the required checks and save the evidence, including incomplete runs.
        ReleaseDecision releaseDecision = QualityGate.Decide(
            calibrationSummary,
            benchmarkPairs,
            evaluationCases.Count,
            benchmarkStatusString);
        var evaluationReport = new EvaluationReport(
            RunDateTimeOffset: runDateTimeOffset,
            RunModels: runModels,
            RunFingerprints: runFingerprints,
            CalibrationStatusString: calibrationSummary switch
            {
                null => "Skipped because calibration was not confirmed.",
                { PassedBool: true } => "Passed.",
                _ => "Failed. See the calibration reasons."
            },
            BenchmarkStatusString: benchmarkStatusString,
            CalibrationObservations: calibrationObservations,
            CalibrationSummary: calibrationSummary,
            BenchmarkPairs: benchmarkPairs,
            ReleaseDecision: releaseDecision,
            RequestTotals: requestBudget.GetTotals());
        string reportPathString = await ReportWriter.WriteAsync(
            folderString,
            evaluationReport,
            cancellationToken);

        // 2. Show what led to the decision and what the learner can change.
        OutputPrinter.PrintResults(
            evaluationReport,
            reportPathString);
        OutputPrinter.PrintTakeaway();
        return evaluationReport;
    }

    private static async Task<bool> ConfirmAsync(
        TextReader confirmationTextReader,
        CancellationToken cancellationToken)
    {
        return string.Equals(
            (await confirmationTextReader.ReadLineAsync(cancellationToken))?.Trim(),
            "RUN",
            StringComparison.OrdinalIgnoreCase);
    }

    // Only the source, question, and parsed answer enter the native evaluators.
    private static async Task<AnswerEvaluation> JudgeAnswerAsync(
        AnswerEvaluation answerEvaluation,
        ChatConfiguration chatConfiguration,
        string modelString,
        RequestBudget requestBudget,
        RequestStage requestStage,
        CancellationToken cancellationToken)
    {
        (JudgeRating groundednessJudgeRating, JudgeRating relevanceJudgeRating) = await JudgeRequest.JudgeAsync(
            answerEvaluation.EvaluationCase.SourceString,
            answerEvaluation.EvaluationCase.QuestionString,
            answerEvaluation.AnswerParseResult.ParsedAnswer!.AnswerString!,
            chatConfiguration,
            modelString,
            requestBudget,
            requestStage,
            cancellationToken);
        return answerEvaluation with
        {
            GroundednessJudgeRating = groundednessJudgeRating,
            RelevanceJudgeRating = relevanceJudgeRating
        };
    }

    private static async Task<AnswerEvaluation> ScoreLiveAnswerAsync(
        EvaluationCase evaluationCase,
        RequestResult requestResult,
        CancellationToken cancellationToken)
    {
        AnswerParseResult answerParseResult = AnswerParser.Parse(requestResult.RequestStatus == RequestStatus.Completed
            ? requestResult.RawResponseString
            : null);
        LocalScore localScore = await LocalScorer.ScoreAsync(
            evaluationCase,
            answerParseResult.ParsedAnswer,
            cancellationToken);
        return RecordLocalChecks(
            evaluationCase,
            requestResult.RawResponseString,
            requestResult,
            answerParseResult,
            localScore);
    }

    // Keep each local measurement visible even when a verified failure makes paid judging unnecessary.
    private static AnswerEvaluation RecordLocalChecks(
        EvaluationCase evaluationCase,
        string? rawAnswerString,
        RequestResult? generationRequestResult,
        AnswerParseResult answerParseResult,
        LocalScore localScore)
    {
        List<string> mandatoryFailureStrings = QualityGate.CheckMandatoryFailures(
            evaluationCase,
            generationRequestResult,
            answerParseResult,
            localScore);
        string skipReasonString = "Judging was not run.";
        if (generationRequestResult is not null)
        {
            skipReasonString = mandatoryFailureStrings.Count > 0
                ? "A mandatory local check failed."
                : "There was no complete answer text to judge.";
            if (localScore.EvidenceStatus == EvidenceStatus.CorrectAbstention)
            {
                skipReasonString = "The answer correctly abstained.";
            }
        }

        JudgeRating skippedJudgeRating = JudgeRequest.Skip(skipReasonString);
        return new AnswerEvaluation(
            EvaluationCase: evaluationCase,
            RawAnswerString: rawAnswerString,
            GenerationRequestResult: generationRequestResult,
            AnswerParseResult: answerParseResult,
            LocalScore: localScore,
            MandatoryFailureStrings: mandatoryFailureStrings,
            GroundednessJudgeRating: skippedJudgeRating,
            RelevanceJudgeRating: skippedJudgeRating);
    }

    private static async Task<AnswerEvaluation> JudgeLiveAnswerAsync(
        AnswerEvaluation answerEvaluation,
        ChatConfiguration chatConfiguration,
        string modelString,
        RequestBudget requestBudget,
        CancellationToken cancellationToken)
    {
        if (answerEvaluation.MandatoryFailureStrings.Count > 0 ||
            answerEvaluation.AnswerParseResult.ParsedAnswer?.AnswerString is null)
        {
            return answerEvaluation;
        }

        return await JudgeAnswerAsync(
            answerEvaluation,
            chatConfiguration,
            modelString,
            requestBudget,
            RequestStage.BenchmarkJudging,
            cancellationToken);
    }
}
