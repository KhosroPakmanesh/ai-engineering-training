using LlmBenchmarking;
using Xunit;

public sealed class AnswerParserTests
{
    // Count syntactic JSON separately from the required object shape.
    [Theory]
    [InlineData(
        "{",
        false)]
    [InlineData(
        "```json\n{\"answer\":null,\"facts\":[],\"quote\":null}\n```",
        false)]
    [InlineData(
        """{"answer":null,"facts":[],"facts":[],"quote":null}""",
        true)]
    [InlineData(
        """{"answer":null,"facts":null,"quote":null}""",
        true)]
    public void Rejected_answers_distinguish_json_from_shape(
        string responseString,
        bool expectedJsonValidBool)
    {
        // Act
        (bool jsonValidBool, BenchmarkAnswer? benchmarkAnswer) = AnswerParser.Parse(responseString);

        // Assert
        Assert.Equal(expectedJsonValidBool, jsonValidBool);
        Assert.Null(benchmarkAnswer);
    }
}
