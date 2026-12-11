using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;
using Xunit;

public class ProfileSchemaValidatorTests
{
    // JSON syntax must be unambiguous before typed conversion.
    [Theory]
    [InlineData("{\"name\":")]
    [InlineData("{} {}")]
    [InlineData("{\"name\":\"Nora\",\"name\":\"Another name\"}")]
    public void Invalid_or_ambiguous_json_is_rejected(string profileString)
    {
        // Arrange
        JsonSchema profileJsonSchema = ResumeTestData.ReadSchema();

        // Act
        // Assert
        Assert.ThrowsAny<JsonException>(() => ProfileSchemaValidator.Validate(
            profileString,
            profileJsonSchema));
    }

    // A syntactically valid object can still have an extra field or a value of the wrong type.
    [Theory]
    [InlineData(
        "unexpected",
        "unexpected")]
    [InlineData(
        "experienceMonths",
        "/experienceMonths")]
    [InlineData(
        "phone",
        "phone")]
    public void Fields_must_follow_the_authored_schema(
        string fieldString,
        string expectedPathString)
    {
        // Arrange
        JsonSchema profileJsonSchema = ResumeTestData.ReadSchema();
        JsonObject profileJsonObject = JsonNode.Parse(ResumeTestData.ReadProfileJson())!.AsObject();
        if (fieldString == "phone")
        {
            profileJsonObject.Remove(fieldString);
        }
        else
        {
            profileJsonObject[fieldString] = "unexpected value";
        }

        // Act
        InvalidDataException invalidDataException = Assert.Throws<InvalidDataException>(() =>
            ProfileSchemaValidator.Validate(
                profileJsonObject.ToJsonString(),
                profileJsonSchema));

        // Assert
        Assert.Contains(
            expectedPathString,
            invalidDataException.Message);
    }

    // The local schema enforces the lower bound even when the SDK sends it as a description.
    [Fact]
    public void A_negative_experience_total_fails_the_local_schema()
    {
        // Arrange
        JsonSchema profileJsonSchema = ResumeTestData.ReadSchema();
        JsonObject profileJsonObject = JsonNode.Parse(ResumeTestData.ReadProfileJson())!.AsObject();
        profileJsonObject["experienceMonths"] = -1;

        // Act
        InvalidDataException invalidDataException = Assert.Throws<InvalidDataException>(() =>
            ProfileSchemaValidator.Validate(
                profileJsonObject.ToJsonString(),
                profileJsonSchema));

        // Assert
        Assert.Contains(
            "/experienceMonths",
            invalidDataException.Message);
    }
}
