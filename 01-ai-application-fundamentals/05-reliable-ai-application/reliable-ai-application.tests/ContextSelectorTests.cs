using Xunit;

public class ContextSelectorTests
{
    // Match whole skill tags case-insensitively while preserving the original role order.
    [Theory]
    [InlineData(
        "c#",
        "R1,R2,R3")]
    [InlineData(
        "C++",
        "R5")]
    [InlineData(
        "C",
        "")]
    public void Selection_uses_whole_skill_tags(
        string skillString,
        string expectedIdsString)
    {
        // Arrange
        Resume resume = ResumeTestData.ReadResume();
        Requirement requirement = ResumeTestData.ReadRequirement() with
        {
            SkillString = skillString
        };
        ResumeInputsValidator.Validate(
            resume,
            requirement);

        // Act
        List<ResumeRole> selectedResumeRoles = ContextSelector.SelectRoles(
            resume.ResumeRoles,
            requirement);

        // Assert
        Assert.Equal(
            expectedIdsString.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries),
            selectedResumeRoles.Select(resumeRole => resumeRole.IdString));
    }
}
