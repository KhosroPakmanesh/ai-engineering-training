using TextSimilarityEvaluation;
using Xunit;

public sealed class AnswerFactCheckerTests
{
    // Both replies name the same people. Only one has the right trainer.
    [Theory]
    [InlineData(
        "Elin trained Luca.",
        true)]
    [InlineData(
        "Luca trained Elin.",
        false)]
    public void Fact_check_confirms_who_trained_whom(
        string answerString,
        bool expectedBool)
    {
        // Arrange
        var similarityInput = new SimilarityInput(
            "Who trained Luca on the deployment process?",
            "Elin trained Luca on the deployment process during his first week.",
            "Elin trained Luca.",
            "Elin trained Luca",
            ["Luca trained Elin"],
            []);

        // Act
        bool factPassedBool = AnswerFactChecker.Check(
            similarityInput,
            answerString);

        // Assert
        Assert.Equal(
            expectedBool,
            factPassedBool);
    }

    // The literal fact rule sees the known negation even when the correct credential appears.
    [Theory]
    [InlineData(
        "Microsoft awarded Elin an Azure Administrator Associate credential.",
        true)]
    [InlineData(
        "Elin did not earn the Azure Administrator Associate certification.",
        false)]
    public void Fact_check_distinguishes_the_paraphrase_and_contradiction(
        string answerString,
        bool expectedBool)
    {
        // Arrange
        var similarityInput = new SimilarityInput(
            "Which certification did Elin earn?",
            "Elin completed the Azure Administrator Associate certification.",
            "Elin earned the Azure Administrator Associate certification.",
            "Azure Administrator Associate",
            ["did not earn"],
            []);

        // Act
        bool factPassedBool = AnswerFactChecker.Check(
            similarityInput,
            answerString);

        // Assert
        Assert.Equal(expectedBool, factPassedBool);
    }
}
