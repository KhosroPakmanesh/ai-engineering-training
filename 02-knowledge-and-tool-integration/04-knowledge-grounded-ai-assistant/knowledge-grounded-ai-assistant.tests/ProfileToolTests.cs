using System.Text.Json;
using ModelContextProtocol.Protocol;
using Xunit;

namespace ResumeKnowledgeAssistant.Tests;

public sealed class ProfileToolTests
{
    [Fact]
    public void A_protocol_error_cannot_be_read_as_a_skill_list()
    {
        // Arrange
        var callToolResult = new CallToolResult
        {
            IsError = true,
            Content =
            [
                new TextContentBlock
                {
                    Text = """["Docker"]"""
                }
            ]
        };

        // Act
        // Assert
        InvalidDataException errorException = Assert.Throws<InvalidDataException>(() =>
            ProfileTool.ReadSkills(callToolResult));
        Assert.Contains(
            "successful JSON result",
            errorException.Message);
    }

    [Fact]
    public void Malformed_tool_json_is_rejected()
    {
        // Arrange
        var callToolResult = new CallToolResult
        {
            Content =
            [
                new TextContentBlock
                {
                    Text = """{"skills": ["Docker"]}"""
                }
            ]
        };

        // Act
        // Assert
        Assert.ThrowsAny<JsonException>(() => ProfileTool.ReadSkills(callToolResult));
    }
}
