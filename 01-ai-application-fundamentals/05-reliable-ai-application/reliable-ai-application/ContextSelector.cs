public static class ContextSelector
{
    // Keep every matching role in source order so selection preserves the dates needed for the total.
    public static List<ResumeRole> SelectRoles(
        List<ResumeRole> resumeRoles,
        Requirement requirement)
    {
        return resumeRoles
            .Where(resumeRole => resumeRole.SkillStrings.Contains(
                requirement.SkillString,
                StringComparer.OrdinalIgnoreCase))
            .ToList();
    }
}
