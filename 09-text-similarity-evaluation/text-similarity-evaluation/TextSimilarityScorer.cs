using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.NLP;

namespace TextSimilarityEvaluation;

public static class TextSimilarityScorer
{
    // Score the same answer and reference twice to show what matching word sequences adds.
    public static async Task<SimilarityScores> ScoreAsync(
        string referenceString,
        string answerString)
    {
        var f1Evaluator = new F1Evaluator();
        var chatResponse = new ChatResponse(new ChatMessage(
            ChatRole.Assistant,
            answerString));
        EvaluationResult f1EvaluationResult = await f1Evaluator.EvaluateAsync(
            [],
            chatResponse,
            additionalContext: [new F1EvaluatorContext(referenceString)]);
        NumericMetric f1NumericMetric = f1EvaluationResult.Get<NumericMetric>(F1Evaluator.F1MetricName);
        double f1Double = f1NumericMetric.Value ?? throw new InvalidDataException("F1 produced no numerical score.");

        var gleuEvaluator = new GLEUEvaluator();
        EvaluationResult gleuEvaluationResult = await gleuEvaluator.EvaluateAsync(
            [],
            chatResponse,
            additionalContext: [new GLEUEvaluatorContext(referenceString)]);
        NumericMetric gleuNumericMetric = gleuEvaluationResult.Get<NumericMetric>(GLEUEvaluator.GLEUMetricName);
        double gleuDouble = gleuNumericMetric.Value ?? throw new InvalidDataException("GLEU produced no numerical score.");

        return new SimilarityScores(
            f1Double,
            gleuDouble);
    }
}
