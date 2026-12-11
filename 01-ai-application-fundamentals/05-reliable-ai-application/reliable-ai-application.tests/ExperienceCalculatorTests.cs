using Xunit;

public class ExperienceCalculatorTests
{
    // The sample's first two roles overlap by six months. The current role uses the supplied date.
    [Fact]
    public void Default_roles_cover_thirty_six_months_across_two_ranges()
    {
        // Arrange
        Resume resume = ResumeTestData.ReadResume();
        Requirement requirement = ResumeTestData.ReadRequirement();
        ResumeInputsValidator.Validate(
            resume,
            requirement);
        List<ResumeRole> selectedResumeRoles = ContextSelector.SelectRoles(
            resume.ResumeRoles,
            requirement);

        // Act
        ExperienceResult experienceResult = ExperienceCalculator.Calculate(
            selectedResumeRoles,
            requirement.EvaluationDateOnly);

        // Assert
        Assert.Equal(
            36,
            experienceResult.TotalMonthsInt);
        Assert.Equal(
            [
                new WorkInterval(
                    new DateOnly(
                        2022,
                        1,
                        1),
                    new DateOnly(
                        2024,
                        1,
                        1)),
                new WorkInterval(
                    new DateOnly(
                        2024,
                        4,
                        1),
                    new DateOnly(
                        2025,
                        4,
                        1))
            ],
            experienceResult.MergedWorkIntervals);
        Assert.Null(selectedResumeRoles[2].EndDateOnly);
    }

    // Serving both halves of a month covers one month, even with repeated or nested intervals.
    [Fact]
    public void Touching_and_duplicate_intervals_count_each_full_month_once()
    {
        // Arrange
        ResumeRole resumeRole = ResumeTestData.ReadResume().ResumeRoles[0];
        ResumeRole firstResumeRole = resumeRole with
        {
            StartDateOnly = new DateOnly(
                2024,
                2,
                1),
            EndDateOnly = new DateOnly(
                2024,
                2,
                15)
        };
        ResumeRole secondResumeRole = resumeRole with
        {
            StartDateOnly = new DateOnly(
                2024,
                2,
                15),
            EndDateOnly = new DateOnly(
                2024,
                3,
                10)
        };

        // Act
        ExperienceResult experienceResult = ExperienceCalculator.Calculate(
            [secondResumeRole, firstResumeRole, firstResumeRole],
            new DateOnly(
                2025,
                4,
                1));

        // Assert
        Assert.Equal(
            1,
            experienceResult.TotalMonthsInt);
        Assert.Single(experienceResult.MergedWorkIntervals);
    }

    // An interval can have complete dates and still cover zero whole calendar months.
    [Fact]
    public void An_exclusive_end_on_leap_day_leaves_february_incomplete()
    {
        // Arrange
        ResumeRole resumeRole = ResumeTestData.ReadResume().ResumeRoles[0] with
        {
            StartDateOnly = new DateOnly(
                2024,
                2,
                1),
            EndDateOnly = new DateOnly(
                2024,
                2,
                29)
        };

        // Act
        ExperienceResult experienceResult = ExperienceCalculator.Calculate(
            [resumeRole],
            new DateOnly(
                2025,
                4,
                1));

        // Assert
        Assert.Equal(
            0,
            experienceResult.TotalMonthsInt);
    }

    // An unknown date remains unknown. The calculator cannot substitute a current-role date for a past role.
    [Fact]
    public void An_undated_past_role_makes_the_total_unknown()
    {
        // Arrange
        ResumeRole resumeRole = ResumeTestData.ReadResume().ResumeRoles[0] with
        {
            EndDateOnly = null
        };

        // Act
        ExperienceResult experienceResult = ExperienceCalculator.Calculate(
            [resumeRole],
            new DateOnly(
                2025,
                4,
                1));

        // Assert
        Assert.Null(experienceResult.TotalMonthsInt);
    }

    // The threshold comparison accepts an exact match and keeps unknown totals distinct from zero.
    [Theory]
    [InlineData(
        36,
        "meets_minimum")]
    [InlineData(
        35,
        "below_minimum")]
    [InlineData(
        null,
        "insufficient_evidence")]
    public void Status_uses_the_threshold_and_preserves_unknown_totals(
        int? totalMonthsInt,
        string expectedStatusString)
    {
        // Arrange
        Requirement requirement = ResumeTestData.ReadRequirement() with
        {
            MinimumMonthsInt = 36
        };
        ExperienceResult experienceResult = new(
            totalMonthsInt,
            []);

        // Act
        string statusString = ExperienceCalculator.GetRequirementStatus(
            experienceResult,
            requirement);

        // Assert
        Assert.Equal(
            expectedStatusString,
            statusString);
    }
}
