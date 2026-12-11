using TextSimilarityEvaluation;
using Xunit;

public sealed class TextSimilarityScorerTests
{
    // A single changed claim can overlap more with the reference than a correct paraphrase.
    [Fact]
    public async Task F1_ranks_overlap_above_the_meaning_of_a_paraphrase()
    {
        // Arrange
        const string referenceString = "Elin earned the Azure Administrator Associate certification.";

        // Act
        SimilarityScores exactSimilarityScores = await TextSimilarityScorer.ScoreAsync(
            referenceString,
            referenceString);
        SimilarityScores paraphraseSimilarityScores = await TextSimilarityScorer.ScoreAsync(
            referenceString,
            "Microsoft awarded Elin an Azure Administrator Associate credential.");
        SimilarityScores contradictionSimilarityScores = await TextSimilarityScorer.ScoreAsync(
            referenceString,
            "Elin did not earn the Azure Administrator Associate certification.");

        // Assert
        Assert.Equal(
            1.0,
            exactSimilarityScores.F1Double);
        Assert.True(contradictionSimilarityScores.F1Double > paraphraseSimilarityScores.F1Double);
        Assert.True(contradictionSimilarityScores.F1Double < exactSimilarityScores.F1Double);
    }

    // Reversing the names keeps every word but changes the order and the claim.
    [Fact]
    public async Task Gleu_distinguishes_answers_that_tie_at_full_f1()
    {
        // Arrange
        const string referenceString = "Elin trained Luca.";

        // Act
        SimilarityScores exactSimilarityScores = await TextSimilarityScorer.ScoreAsync(
            referenceString,
            referenceString);
        SimilarityScores reversedSimilarityScores = await TextSimilarityScorer.ScoreAsync(
            referenceString,
            "Luca trained Elin.");

        // Assert
        Assert.Equal(
            1.0,
            exactSimilarityScores.F1Double);
        Assert.Equal(
            1.0,
            reversedSimilarityScores.F1Double);
        Assert.Equal(
            1.0,
            exactSimilarityScores.GleuDouble);
        Assert.True(reversedSimilarityScores.GleuDouble < exactSimilarityScores.GleuDouble);
    }
}
