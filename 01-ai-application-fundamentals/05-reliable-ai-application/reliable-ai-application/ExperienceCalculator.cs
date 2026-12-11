public static class ExperienceCalculator
{
    public const string InsufficientEvidenceString = "insufficient_evidence";

    // Count complete months across the union of the selected work dates.
    public static ExperienceResult Calculate(
        List<ResumeRole> selectedResumeRoles,
        DateOnly evaluationDateOnly)
    {
        var workIntervals = new List<WorkInterval>();
        foreach (ResumeRole resumeRole in selectedResumeRoles)
        {
            DateOnly? endDateOnly = resumeRole.IsCurrentBool ? evaluationDateOnly : resumeRole.EndDateOnly;
            if (resumeRole.StartDateOnly is not DateOnly startDateOnly || endDateOnly is not DateOnly resolvedDateOnly)
            {
                // A missing date prevents an exact total across all selected roles.
                return new(
                    null,
                    []);
            }

            if (startDateOnly < resolvedDateOnly)
            {
                workIntervals.Add(new(
                    startDateOnly,
                    resolvedDateOnly));
            }
        }

        List<WorkInterval> mergedWorkIntervals = MergeIntervals(workIntervals);
        int totalMonthsInt = 0;
        foreach (WorkInterval workInterval in mergedWorkIntervals)
        {
            // Skip a partial first month. The exclusive end must reach the next month's first day.
            int firstMonthInt = workInterval.StartDateOnly.Year * 12 + workInterval.StartDateOnly.Month - 1;
            if (workInterval.StartDateOnly.Day != 1)
            {
                firstMonthInt++;
            }

            int endMonthInt = workInterval.EndDateOnly.Year * 12 + workInterval.EndDateOnly.Month - 1;
            totalMonthsInt += Math.Max(
                0,
                endMonthInt - firstMonthInt);
        }

        return new(
            totalMonthsInt,
            mergedWorkIntervals);
    }

    // Merge touching intervals too, since two roles together can cover one whole month.
    private static List<WorkInterval> MergeIntervals(List<WorkInterval> workIntervals)
    {
        var mergedWorkIntervals = new List<WorkInterval>();
        foreach (WorkInterval workInterval in workIntervals.OrderBy(workInterval => workInterval.StartDateOnly))
        {
            if (mergedWorkIntervals.Count == 0 || workInterval.StartDateOnly > mergedWorkIntervals[^1].EndDateOnly)
            {
                mergedWorkIntervals.Add(workInterval);
            }
            else if (workInterval.EndDateOnly > mergedWorkIntervals[^1].EndDateOnly)
            {
                mergedWorkIntervals[^1] = mergedWorkIntervals[^1] with
                {
                    EndDateOnly = workInterval.EndDateOnly
                };
            }
        }

        return mergedWorkIntervals;
    }

    // A threshold decision is a local rule, so the profile must copy the checked status.
    public static string GetRequirementStatus(
        ExperienceResult experienceResult,
        Requirement requirement)
    {
        if (experienceResult.TotalMonthsInt is not int totalMonthsInt)
        {
            return InsufficientEvidenceString;
        }

        return totalMonthsInt >= requirement.MinimumMonthsInt ? "meets_minimum" : "below_minimum";
    }
}
