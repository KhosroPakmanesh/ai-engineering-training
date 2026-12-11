using Xunit;

public class ProfileValidatorTests
{
    // Change one otherwise valid claim at a time to see the specific source or calculation rule fail.
    [Theory]
    [InlineData(
        "phone",
        "/phone")]
    [InlineData(
        "excluded role",
        "/roles/0/sourceId")]
    [InlineData(
        "duplicate role",
        "/roles/3/sourceId repeats")]
    [InlineData(
        "missing role",
        "/roles is missing selected role R1")]
    [InlineData(
        "changed quote",
        "/roles/0/highlight")]
    [InlineData(
        "wrong source quote",
        "/roles/0/highlight")]
    [InlineData(
        "inferred date",
        "/roles/2/endDate")]
    [InlineData(
        "wrong status",
        "/requirementStatus")]
    public void Schema_valid_claims_still_need_their_source_and_calculation(
        string scenarioString,
        string expectedPathString)
    {
        // Arrange
        Resume resume = ResumeTestData.ReadResume();
        List<ResumeRole> selectedResumeRoles = ContextSelector.SelectRoles(
            resume.ResumeRoles,
            ResumeTestData.ReadRequirement());
        ExperienceResult experienceResult = new(
            36,
            []);
        CandidateProfile candidateProfile = ChangeClaim(
            ResumeTestData.ReadProfile(),
            scenarioString);

        // Act
        InvalidDataException invalidDataException = Assert.Throws<InvalidDataException>(() =>
            ProfileValidator.Validate(
                candidateProfile,
                resume,
                selectedResumeRoles,
                experienceResult,
                "meets_minimum"));

        // Assert
        Assert.Contains(
            expectedPathString,
            invalidDataException.Message);
    }

    // Each mutation changes one claim so the test identifies the rule that rejected it.
    private static CandidateProfile ChangeClaim(
        CandidateProfile candidateProfile,
        string scenarioString)
    {
        switch (scenarioString)
        {
            case "phone":
                return candidateProfile with
                {
                    PhoneString = "555-0101"
                };
            case "excluded role":
                candidateProfile.ProfileRoles[0] = candidateProfile.ProfileRoles[0] with
                {
                    SourceIdString = "R4"
                };
                break;
            case "duplicate role":
                candidateProfile.ProfileRoles.Add(candidateProfile.ProfileRoles[0]);
                break;
            case "missing role":
                candidateProfile.ProfileRoles.RemoveAt(0);
                break;
            case "changed quote":
                candidateProfile.ProfileRoles[0] = candidateProfile.ProfileRoles[0] with
                {
                    HighlightString = "Built reconciliation services using C#."
                };
                break;
            case "wrong source quote":
                candidateProfile.ProfileRoles[0] = candidateProfile.ProfileRoles[0] with
                {
                    HighlightString = candidateProfile.ProfileRoles[1].HighlightString
                };
                break;
            case "inferred date":
                candidateProfile.ProfileRoles[2] = candidateProfile.ProfileRoles[2] with
                {
                    EndDateOnly = new DateOnly(
                        2025,
                        4,
                        1)
                };
                break;
            case "wrong status":
                return candidateProfile with
                {
                    RequirementStatusString = "below_minimum"
                };
            default:
                throw new ArgumentOutOfRangeException(nameof(scenarioString));
        }

        return candidateProfile;
    }
}
