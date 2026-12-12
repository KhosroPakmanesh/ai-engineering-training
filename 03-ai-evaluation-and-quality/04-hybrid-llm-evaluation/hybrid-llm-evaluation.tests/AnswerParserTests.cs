using Xunit;

namespace HybridLlmEvaluation;

public sealed class AnswerParserTests
{
    // A legitimate missing answer still satisfies the response shape.
    [Fact]
    public void Explicit_nulls_make_a_valid_abstention()
    {
        // Act
        AnswerParseResult answerParseResult = AnswerParser.Parse("""{"answer":null,"quote":null}""");

        // Assert
        Assert.True(answerParseResult.JsonValidBool);
        Assert.True(answerParseResult.StructureValidBool);
        Assert.NotNull(answerParseResult.ParsedAnswer);
        Assert.Null(answerParseResult.ParsedAnswer.AnswerString);
        Assert.Null(answerParseResult.ParsedAnswer.QuoteString);
    }

    // Syntax and the required object shape are separate checks.
    [Theory]
    [InlineData(
        """{"answer":""",
        false,
        null)]
    [InlineData(
        """{"answer":null,"answer":"duplicate"}""",
        true,
        false)]
    [InlineData(
        """{"answer":2,"quote":null}""",
        true,
        false)]
    [InlineData(
        """{"answer":" ","quote":null}""",
        true,
        false)]
    [InlineData(
        """{"answer":null,"quote":null,"extra":false}""",
        true,
        false)]
    public void Rejected_reply_preserves_the_reason(
        string rawAnswerString,
        bool jsonValidBool,
        bool? structureValidBool)
    {
        // Act
        AnswerParseResult answerParseResult = AnswerParser.Parse(rawAnswerString);

        // Assert
        Assert.Equal(
            jsonValidBool,
            answerParseResult.JsonValidBool);
        Assert.Equal(
            structureValidBool,
            answerParseResult.StructureValidBool);
        Assert.Null(answerParseResult.ParsedAnswer);
    }
}
