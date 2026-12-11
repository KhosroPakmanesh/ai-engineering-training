public static class ProfileValidator
{
    // Check independent claims together so the learner can inspect every failed field.
    public static void Validate(
        CandidateProfile candidateProfile,
        Resume resume,
        List<ResumeRole> selectedResumeRoles,
        ExperienceResult experienceResult,
        string requirementStatusString)
    {
        var errorStrings = new List<string>();
        ValidateIdentity(
            candidateProfile,
            resume,
            errorStrings);
        ValidateRoles(
            candidateProfile.ProfileRoles,
            selectedResumeRoles,
            errorStrings);
        ValidateCalculation(
            candidateProfile,
            experienceResult,
            requirementStatusString,
            errorStrings);

        if (errorStrings.Count > 0)
        {
            throw new InvalidDataException(string.Join(
                Environment.NewLine,
                errorStrings));
        }
    }

    // Exact equality preserves both stated identity facts and unknown values.
    private static void ValidateIdentity(
        CandidateProfile candidateProfile,
        Resume resume,
        List<string> errorStrings)
    {
        if (candidateProfile.NameString != resume.NameString)
        {
            errorStrings.Add("/name must match the name in the résumé.");
        }

        if (candidateProfile.PhoneString != resume.PhoneString)
        {
            errorStrings.Add("/phone must match the résumé, including null for an unknown phone number.");
        }
    }

    // Require one entry per selected role. An ID from another role cannot support a claim.
    private static void ValidateRoles(
        List<ProfileRole> profileRoles,
        List<ResumeRole> selectedResumeRoles,
        List<string> errorStrings)
    {
        Dictionary<string, ResumeRole> selectedResumeRolesDictionary = selectedResumeRoles.ToDictionary(
            resumeRole => resumeRole.IdString,
            StringComparer.Ordinal);
        var seenIdStringsHashSet = new HashSet<string>(StringComparer.Ordinal);
        for (int indexInt = 0; indexInt < profileRoles.Count; indexInt++)
        {
            ProfileRole profileRole = profileRoles[indexInt];
            string pathString = $"/roles/{indexInt}";
            if (!selectedResumeRolesDictionary.TryGetValue(
                profileRole.SourceIdString,
                out ResumeRole? resumeRole))
            {
                errorStrings.Add($"{pathString}/sourceId must name a selected role.");
                continue;
            }

            if (!seenIdStringsHashSet.Add(profileRole.SourceIdString))
            {
                errorStrings.Add($"{pathString}/sourceId repeats role {profileRole.SourceIdString}.");
            }

            ValidateRoleFacts(
                profileRole,
                resumeRole,
                pathString,
                errorStrings);
        }

        foreach (ResumeRole resumeRole in selectedResumeRoles)
        {
            if (!seenIdStringsHashSet.Contains(resumeRole.IdString))
            {
                errorStrings.Add($"/roles is missing selected role {resumeRole.IdString}.");
            }
        }
    }

    // The exact excerpt must belong to this role. A quote from a different role cannot pass.
    private static void ValidateRoleFacts(
        ProfileRole profileRole,
        ResumeRole resumeRole,
        string pathString,
        List<string> errorStrings)
    {
        if (profileRole.EmployerString != resumeRole.EmployerString)
        {
            errorStrings.Add($"{pathString}/employer must match the selected role.");
        }

        if (profileRole.TitleString != resumeRole.TitleString)
        {
            errorStrings.Add($"{pathString}/title must match the selected role.");
        }

        if (profileRole.StartDateOnly != resumeRole.StartDateOnly)
        {
            errorStrings.Add($"{pathString}/startDate must match the selected role.");
        }

        if (profileRole.EndDateOnly != resumeRole.EndDateOnly)
        {
            errorStrings.Add($"{pathString}/endDate must match the selected role.");
        }

        bool supportedHighlightBool = resumeRole.HighlightStrings.Count == 0
            ? profileRole.HighlightString is null
            : resumeRole.HighlightStrings.Contains(
                profileRole.HighlightString,
                StringComparer.Ordinal);
        if (!supportedHighlightBool)
        {
            errorStrings.Add($"{pathString}/highlight must copy an exact excerpt from the selected role.");
        }
    }

    // A response can follow the schema and still disagree with the actual calculation.
    private static void ValidateCalculation(
        CandidateProfile candidateProfile,
        ExperienceResult experienceResult,
        string requirementStatusString,
        List<string> errorStrings)
    {
        if (candidateProfile.ExperienceMonthsInt != experienceResult.TotalMonthsInt)
        {
            errorStrings.Add("/experienceMonths must match the total returned by CalculateExperience.");
        }

        if (candidateProfile.RequirementStatusString != requirementStatusString)
        {
            errorStrings.Add("/requirementStatus must match the checked result for the requirement.");
        }
    }
}
