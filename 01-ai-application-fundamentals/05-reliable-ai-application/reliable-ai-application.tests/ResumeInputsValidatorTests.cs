using Xunit;

public class ResumeInputsValidatorTests
{
    // A duplicated ID would make a later citation ambiguous, even if the role itself is well formed.
    [Fact]
    public void Repeated_role_ids_are_rejected()
    {
        // Arrange
        Resume resume = ResumeTestData.ReadResume();
        resume.ResumeRoles.Add(resume.ResumeRoles[0]);
        Requirement requirement = ResumeTestData.ReadRequirement();

        // Act
        InvalidDataException invalidDataException = Assert.Throws<InvalidDataException>(() =>
            ResumeInputsValidator.Validate(
                resume,
                requirement));

        // Assert
        Assert.Contains(
            "/roles/5/id",
            invalidDataException.Message);
    }

    // Closed and current roles both need a usable date range when start and end are known.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_resolved_end_before_the_start_is_rejected(bool isCurrentBool)
    {
        // Arrange
        Resume resume = ResumeTestData.ReadResume();
        resume.ResumeRoles[0] = resume.ResumeRoles[0] with
        {
            IsCurrentBool = isCurrentBool,
            StartDateOnly = new DateOnly(
                2026,
                1,
                1),
            EndDateOnly = isCurrentBool ? null : new DateOnly(
                2025,
                1,
                1)
        };
        Requirement requirement = ResumeTestData.ReadRequirement();

        // Act
        InvalidDataException invalidDataException = Assert.Throws<InvalidDataException>(() =>
            ResumeInputsValidator.Validate(
                resume,
                requirement));

        // Assert
        Assert.Contains(
            "/roles/0/endDate precedes the start date",
            invalidDataException.Message);
    }
}
