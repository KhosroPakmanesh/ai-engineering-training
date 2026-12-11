public static class ResumeInputsValidator
{
    // Reject invalid source data before selecting context or starting paid work.
    public static void Validate(
        Resume resume,
        Requirement requirement)
    {
        ValidateRequirement(requirement);
        ValidateIdentity(resume);
        ValidateRoles(
            resume.ResumeRoles,
            requirement.EvaluationDateOnly);
    }

    // One exact skill tag and a positive threshold define the requirement.
    private static void ValidateRequirement(Requirement requirement)
    {
        if (string.IsNullOrWhiteSpace(requirement.SkillString) ||
            requirement.SkillString != requirement.SkillString.Trim())
        {
            throw new InvalidDataException(
                "requirement.json /skill must be a nonempty skill tag without outer spaces.");
        }

        if (requirement.MinimumMonthsInt <= 0)
        {
            throw new InvalidDataException("requirement.json /minimumMonths must be greater than zero.");
        }
    }

    // The sample requires a name and represents an unknown phone number with null.
    private static void ValidateIdentity(Resume resume)
    {
        if (string.IsNullOrWhiteSpace(resume.NameString))
        {
            throw new InvalidDataException("resume.json /name must be nonempty.");
        }

        if (resume.PhoneString is not null && string.IsNullOrWhiteSpace(resume.PhoneString))
        {
            throw new InvalidDataException("resume.json /phone must be a nonempty string or null.");
        }
    }

    // Unique IDs let later stages identify the same source role.
    private static void ValidateRoles(
        List<ResumeRole> resumeRoles,
        DateOnly evaluationDateOnly)
    {
        var idStringsHashSet = new HashSet<string>(StringComparer.Ordinal);
        for (int indexInt = 0; indexInt < resumeRoles.Count; indexInt++)
        {
            ResumeRole resumeRole = resumeRoles[indexInt];
            string pathString = $"resume.json /roles/{indexInt}";

            if (resumeRole is null)
            {
                throw new InvalidDataException($"{pathString} must contain a role.");
            }

            if (string.IsNullOrWhiteSpace(resumeRole.IdString) || !idStringsHashSet.Add(resumeRole.IdString))
            {
                throw new InvalidDataException($"{pathString}/id must be nonempty and unique.");
            }

            ValidateRoleFacts(
                resumeRole,
                pathString);
            ValidateRoleDates(
                resumeRole,
                evaluationDateOnly,
                pathString);
        }
    }

    // Empty highlights are allowed so the profile can show that the resume gives none.
    private static void ValidateRoleFacts(
        ResumeRole resumeRole,
        string pathString)
    {
        if (string.IsNullOrWhiteSpace(resumeRole.EmployerString))
        {
            throw new InvalidDataException($"{pathString}/employer must be nonempty.");
        }

        if (string.IsNullOrWhiteSpace(resumeRole.TitleString))
        {
            throw new InvalidDataException($"{pathString}/title must be nonempty.");
        }

        if (resumeRole.SkillStrings.Any(skillString =>
                string.IsNullOrWhiteSpace(skillString) || skillString != skillString.Trim()))
        {
            throw new InvalidDataException($"{pathString}/skills must contain nonempty tags without outer spaces.");
        }

        if (resumeRole.HighlightStrings.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidDataException($"{pathString}/highlights must contain nonempty excerpts.");
        }
    }

    // A missing end date closes at the evaluation date only when the source says the role is current.
    private static void ValidateRoleDates(
        ResumeRole resumeRole,
        DateOnly evaluationDateOnly,
        string pathString)
    {
        if (resumeRole.IsCurrentBool && resumeRole.EndDateOnly.HasValue)
        {
            throw new InvalidDataException($"{pathString}/endDate must be null for a current role.");
        }

        DateOnly? endDateOnly = resumeRole.IsCurrentBool ? evaluationDateOnly : resumeRole.EndDateOnly;
        if (endDateOnly < resumeRole.StartDateOnly)
        {
            throw new InvalidDataException($"{pathString}/endDate precedes the start date.");
        }
    }
}
