using System.Text.Json;
using LlmAsAJudge;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Quality;

try
{
    //------------------------------------------------------------------------//
    //                              PREPARATION                               //
    //------------------------------------------------------------------------//

    // 1. Load the saved answers and complete the human-rating checks before judging.
    string folderString = AppContext.BaseDirectory;
    string inputJsonString = await File.ReadAllTextAsync(Path.Combine(
        folderString,
        "SampleData",
        "CalibrationCases.json"));
    List<JudgeCase> judgeCases = JsonSerializer.Deserialize<List<JudgeCase>>(inputJsonString)
        ?? throw new InvalidDataException("CalibrationCases.json must contain a list of cases.");
    JudgeCaseValidator.Validate(judgeCases);
    List<PreparedJudgeCase> preparedJudgeCases = JudgeRequest.Prepare(judgeCases);

    // 2. Confirm the request budget before opening a client.
    ProviderSettings providerSettings = await SettingsReader.ReadSettingsAsync(folderString);
    OutputPrinter.PrintIntroduction(
        providerSettings,
        preparedJudgeCases.Count);
    OutputPrinter.PrintConfirmation();
    if (Console.ReadLine() != "RUN")
    {
        OutputPrinter.PrintDeclined();
        return 0;
    }

    //------------------------------------------------------------------------//
    //                                 JUDGING                                //
    //------------------------------------------------------------------------//

    // 1. The .NET evaluators use the existing chat API and preserve their own scoring prompts.
    var aiClientFactory = new AiClientFactory();
    using IChatClient judgeIChatClient = aiClientFactory.CreateClient(providerSettings)
        .AsBuilder()
        .ConfigureOptions(chatOptions => chatOptions.MaxOutputTokens = JudgeRequest.MaxOutputTokensInt)
        .Use(
            JudgeRequest.CheckResponseAsync,
            null)
        .Build();
    var chatConfiguration = new ChatConfiguration(judgeIChatClient);
    var groundednessEvaluator = new GroundednessEvaluator();
    var relevanceEvaluator = new RelevanceEvaluator();

    // 2. Judge the same saved answer for source support and for relevance to the question.
    var judgeCaseResults = new List<JudgeCaseResult>();
    foreach (PreparedJudgeCase preparedJudgeCase in preparedJudgeCases)
    {
        JudgeCase judgeCase = preparedJudgeCase.JudgeCase;
        OutputPrinter.PrintProgress(judgeCase);
        CriterionResult groundednessCriterionResult = await JudgeCriterionAsync(
            groundednessEvaluator,
            GroundednessEvaluator.GroundednessMetricName,
            judgeCase.HumanGroundednessInt,
            [],
            preparedJudgeCase.AnswerChatResponse,
            [preparedJudgeCase.GroundednessEvaluatorContext],
            chatConfiguration);
        CriterionResult relevanceCriterionResult = await JudgeCriterionAsync(
            relevanceEvaluator,
            RelevanceEvaluator.RelevanceMetricName,
            judgeCase.HumanRelevanceInt,
            [preparedJudgeCase.QuestionChatMessage],
            preparedJudgeCase.AnswerChatResponse,
            [],
            chatConfiguration);
        judgeCaseResults.Add(new JudgeCaseResult(
            judgeCase,
            groundednessCriterionResult,
            relevanceCriterionResult));
    }

    //------------------------------------------------------------------------//
    //                          RESULTS AND TAKEAWAY                          //
    //------------------------------------------------------------------------//

    // 1. Save each judgment with its human rating so disagreements can be investigated.
    DateTimeOffset runDateTimeOffset = DateTimeOffset.UtcNow;
    string reportPathString = Path.Combine(
        folderString,
        $"judge-results-{runDateTimeOffset:yyyyMMdd-HHmmss-fffffff}.json");
    var reportJsonSerializerOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
    await File.WriteAllTextAsync(
        reportPathString,
        JsonSerializer.Serialize(new
        {
            runDateTimeOffset,
            ProviderString = providerSettings.NameString,
            providerSettings.ModelString,
            judgeCaseResults
        },
        reportJsonSerializerOptions));

    // 2. Review agreement among usable ratings and surface failed requests separately.
    OutputPrinter.PrintResults(
        judgeCaseResults,
        reportPathString);
    OutputPrinter.PrintTakeaway();
    return judgeCaseResults.Any(judgeCaseResult =>
        judgeCaseResult.GroundednessCriterionResult.ErrorString is not null ||
        judgeCaseResult.RelevanceCriterionResult.ErrorString is not null) ? 1 : 0;
}
catch (Exception errorException)
{
    Console.Error.WriteLine(errorException.Message);
    return 1;
}

// One failed criterion should stay visible without removing the other observations.
async Task<CriterionResult> JudgeCriterionAsync(
    IEvaluator iEvaluator,
    string criterionString,
    int humanRatingInt,
    List<ChatMessage> chatMessages,
    ChatResponse answerChatResponse,
    List<EvaluationContext> evaluationContexts,
    ChatConfiguration chatConfiguration)
{
    try
    {
        EvaluationResult evaluationResult = await JudgeRequest.RequestAsync(
            iEvaluator,
            chatMessages,
            answerChatResponse,
            chatConfiguration,
            evaluationContexts);
        return JudgeScoreReader.Read(
            criterionString,
            humanRatingInt,
            evaluationResult);
    }
    catch (OperationCanceledException)
    {
        return new CriterionResult(
            criterionString,
            humanRatingInt,
            null,
            null,
            $"The judge request exceeded the {AiClientFactory.RequestTimeoutSeconds}-second limit.");
    }
    catch (Exception errorException)
    {
        return new CriterionResult(
            criterionString,
            humanRatingInt,
            null,
            null,
            errorException.Message);
    }
}
