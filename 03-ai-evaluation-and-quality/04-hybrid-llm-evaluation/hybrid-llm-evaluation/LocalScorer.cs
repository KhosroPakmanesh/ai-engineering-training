using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.NLP;

namespace HybridLlmEvaluation;

public static class LocalScorer
{
    // Use the answer text alone. A citation cannot earn fact or similarity credit.
    public static async Task<LocalScore> ScoreAsync(
        EvaluationCase evaluationCase,
        ParsedAnswer? parsedAnswer,
        CancellationToken cancellationToken = default)
    {
        if (parsedAnswer is null)
        {
            return new LocalScore(
                FactRecallDouble: null,
                MatchedFactNameStrings: [],
                MissingFactNameStrings: [],
                ForbiddenPhraseStrings: [],
                ExactMatchBool: null,
                EvidenceStatus: EvidenceStatus.Unavailable,
                AbstentionCorrectBool: null,
                F1Double: null,
                GleuDouble: null);
        }

        string? answerString = parsedAnswer.AnswerString;
        List<string> matchedFactNameStrings = [];
        List<string> missingFactNameStrings = [];
        foreach (ExpectedFact expectedFact in evaluationCase.ExpectedFacts)
        {
            if (answerString is not null && expectedFact.PhraseStrings.Any(phraseString => ContainsPhrase(
                answerString,
                phraseString)))
            {
                matchedFactNameStrings.Add(expectedFact.NameString);
            }
            else
            {
                missingFactNameStrings.Add(expectedFact.NameString);
            }
        }

        List<string> forbiddenPhraseStrings = answerString is null ? [] : evaluationCase.ForbiddenPhraseStrings
            .Where(phraseString => ContainsPhrase(
                answerString,
                phraseString))
            .ToList();

        bool expectsAbstentionBool = evaluationCase.EvaluationCaseKind == EvaluationCaseKind.MissingInformation;
        bool abstentionCorrectBool = expectsAbstentionBool
            ? answerString is null && parsedAnswer.QuoteString is null
            : answerString is not null;

        bool exactMatchBool = evaluationCase.EvaluationCaseKind switch
        {
            EvaluationCaseKind.MissingInformation => abstentionCorrectBool,
            EvaluationCaseKind.ClosedForm => answerString is not null &&
                evaluationCase.AcceptedAnswerStrings.Contains(
                    answerString.Trim(),
                    StringComparer.OrdinalIgnoreCase),
            _ => string.Equals(
                answerString?.Trim(),
                evaluationCase.ReferenceAnswerString,
                StringComparison.OrdinalIgnoreCase)
        };

        (double? f1Double, double? gleuDouble) = (null, null);
        if (answerString is not null && evaluationCase.ReferenceAnswerString is string referenceAnswerString)
        {
            (f1Double, gleuDouble) = await ScoreSimilarityAsync(
                answerString,
                referenceAnswerString,
                cancellationToken);
        }

        return new LocalScore(
            FactRecallDouble: evaluationCase.ExpectedFacts.Count == 0
                ? null
                : (double)matchedFactNameStrings.Count / evaluationCase.ExpectedFacts.Count,
            MatchedFactNameStrings: matchedFactNameStrings,
            MissingFactNameStrings: missingFactNameStrings,
            ForbiddenPhraseStrings: forbiddenPhraseStrings,
            ExactMatchBool: exactMatchBool,
            EvidenceStatus: CheckEvidence(
                evaluationCase,
                parsedAnswer),
            AbstentionCorrectBool: abstentionCorrectBool,
            F1Double: f1Double,
            GleuDouble: gleuDouble);
    }

    // Match listed phrases as complete words, so a similarly spelled word does not trigger a rule.
    internal static bool ContainsPhrase(
        string textString,
        string phraseString)
    {
        return Regex.IsMatch(
            textString,
            $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(phraseString)}(?![\p{{L}}\p{{N}}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    // A quote can be present in the resume and still omit the passage needed for the answer.
    private static EvidenceStatus CheckEvidence(
        EvaluationCase evaluationCase,
        ParsedAnswer parsedAnswer)
    {
        if (parsedAnswer.AnswerString is null)
        {
            if (parsedAnswer.QuoteString is not null)
            {
                return EvidenceStatus.UnexpectedQuote;
            }

            return evaluationCase.EvaluationCaseKind == EvaluationCaseKind.MissingInformation
                ? EvidenceStatus.CorrectAbstention
                : EvidenceStatus.Missing;
        }

        if (parsedAnswer.QuoteString is not string quoteString)
        {
            return EvidenceStatus.Missing;
        }

        if (!evaluationCase.SourceString.Contains(
            quoteString,
            StringComparison.Ordinal))
        {
            return EvidenceStatus.QuoteNotFound;
        }

        return evaluationCase.EvidenceAnchorStrings.All(anchorString => quoteString.Contains(
            anchorString,
            StringComparison.Ordinal))
            ? EvidenceStatus.ExactAndAnchored
            : EvidenceStatus.ExactWithoutAllAnchors;
    }

    // Both native NLP evaluators work locally with the same parsed answer and reference.
    private static async Task<(double? F1Double, double? GleuDouble)> ScoreSimilarityAsync(
        string answerString,
        string referenceAnswerString,
        CancellationToken cancellationToken)
    {
        var answerChatResponse = new ChatResponse(new ChatMessage(
            ChatRole.Assistant,
            answerString));
        EvaluationResult f1EvaluationResult = await new F1Evaluator().EvaluateAsync(
            [],
            answerChatResponse,
            additionalContext: [new F1EvaluatorContext(referenceAnswerString)],
            cancellationToken: cancellationToken);
        EvaluationResult gleuEvaluationResult = await new GLEUEvaluator().EvaluateAsync(
            [],
            answerChatResponse,
            additionalContext: [new GLEUEvaluatorContext(referenceAnswerString)],
            cancellationToken: cancellationToken);

        return (
            f1EvaluationResult.Get<NumericMetric>(F1Evaluator.F1MetricName).Value,
            gleuEvaluationResult.Get<NumericMetric>(GLEUEvaluator.GLEUMetricName).Value);
    }
}
