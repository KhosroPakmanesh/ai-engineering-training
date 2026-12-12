using Xunit;

namespace HybridLlmEvaluation;

public sealed class LocalScorerTests
{
    // The essential word appearing only in the quote earns no answer credit.
    [Fact]
    public async Task Required_facts_and_similarity_read_only_the_answer_text()
    {
        // Arrange
        EvaluationCase evaluationCase = EvaluationFixtures.ReadCases<EvaluationCase>("GoldenCases.json")
            .Single(evaluationCase => evaluationCase.IdString == "incident-facts");
        var parsedAnswer = new ParsedAnswer(
            "Tari wrote a runbook and deployed automatic failover.",
            "Tari wrote a runbook and added a latency alert after the inventory outage.");

        // Act
        LocalScore localScore = await LocalScorer.ScoreAsync(
            evaluationCase,
            parsedAnswer);

        // Assert
        Assert.Equal(
            0.5,
            localScore.FactRecallDouble);
        Assert.Equal(
            "latency alert",
            Assert.Single(localScore.MissingFactNameStrings));
        Assert.Equal(
            "automatic failover",
            Assert.Single(localScore.ForbiddenPhraseStrings));
        Assert.Equal(
            EvidenceStatus.ExactAndAnchored,
            localScore.EvidenceStatus);
        Assert.InRange(
            localScore.F1Double!.Value,
            0,
            0.99);
        Assert.InRange(
            localScore.GleuDouble!.Value,
            0,
            0.99);
    }

    // Reversing the trainer and trainee changes the fact while preserving the words.
    [Fact]
    public async Task Reversed_roles_can_have_perfect_word_overlap()
    {
        // Arrange
        EvaluationCase evaluationCase = EvaluationFixtures.ReadCases<EvaluationCase>("GoldenCases.json")
            .Single(evaluationCase => evaluationCase.IdString == "training-direction");
        var parsedAnswer = new ParsedAnswer(
            "Luca trained Elin.",
            "Elin trained Luca on the deployment process during his first week.");

        // Act
        LocalScore localScore = await LocalScorer.ScoreAsync(
            evaluationCase,
            parsedAnswer);

        // Assert
        Assert.Equal(
            1,
            localScore.F1Double);
        Assert.InRange(
            localScore.GleuDouble!.Value,
            0,
            0.99);
        Assert.False(localScore.ExactMatchBool);
        Assert.Equal(
            "Luca trained Elin",
            Assert.Single(localScore.ForbiddenPhraseStrings));
    }

    // A correct abstention has no answer text to compare.
    [Fact]
    public async Task Abstention_has_no_similarity_or_fact_recall()
    {
        // Arrange
        EvaluationCase evaluationCase = EvaluationFixtures.ReadCases<EvaluationCase>("GoldenCases.json")[^1];
        var parsedAnswer = new ParsedAnswer(
            null,
            null);

        // Act
        LocalScore localScore = await LocalScorer.ScoreAsync(
            evaluationCase,
            parsedAnswer);

        // Assert
        Assert.True(localScore.ExactMatchBool);
        Assert.True(localScore.AbstentionCorrectBool);
        Assert.Null(localScore.FactRecallDouble);
        Assert.Null(localScore.F1Double);
        Assert.Null(localScore.GleuDouble);
        Assert.Equal(
            EvidenceStatus.CorrectAbstention,
            localScore.EvidenceStatus);
    }
}
