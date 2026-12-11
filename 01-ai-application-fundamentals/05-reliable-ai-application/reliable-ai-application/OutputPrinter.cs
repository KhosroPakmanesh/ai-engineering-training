using System.Text.Json;
using Microsoft.Extensions.AI;
using static ConsoleOutput;

public static class OutputPrinter
{
    // Show which source roles the skill tag selects before the model receives any context.
    public static void PrintIntroduction(
        Requirement requirement,
        List<ResumeRole> selectedResumeRoles,
        List<ResumeRole> excludedResumeRoles)
    {
        PrintHeading("Reliable AI Application: check a résumé profile");
        PrintColoredLine(
            $"REQUIREMENT | {requirement.MinimumMonthsInt}+ full calendar months of {requirement.SkillString} work",
            ConsoleColor.Cyan);
        Console.WriteLine("SOURCE | SampleData/resume.json");
        Console.WriteLine($"EVALUATION DATE | {requirement.EvaluationDateOnly:yyyy-MM-dd} for current roles");
        PrintRoleIds(
            "INCLUDED",
            selectedResumeRoles,
            ConsoleColor.Cyan);
        PrintRoleIds(
            "EXCLUDED",
            excludedResumeRoles,
            ConsoleColor.DarkYellow);
    }

    // Preserve the difference between an evidence outcome and an error.
    public static void PrintInsufficientContext()
    {
        PrintColoredLine(
            "STATUS | Insufficient evidence. No role has the requested skill tag.",
            ConsoleColor.DarkYellow);
        Console.WriteLine("MODEL CALLS | 0");
    }

    // Name both model calls and show the shared retry and deadline settings.
    public static void PrintRequestPlan(ProviderSettings providerSettings)
    {
        PrintHeading("\nRequest plan");
        PrintColoredLine(
            $"PROVIDER | {providerSettings.NameString} | MODEL | {providerSettings.ModelString}",
            ConsoleColor.Gray);
        Console.WriteLine(
            $"One agent, {ResumeAssistant.ModelCallCountInt} model calls. " +
            "First request the calculator, then draft the profile.");
        PrintColoredLine(
            $"{AiClientFactory.RequestTimeoutSeconds}-second deadline. " +
            $"Up to {AiClientFactory.MaxRetries} HTTP retries per model call.",
            ConsoleColor.Gray);
    }

    // Display the result only when the caller has accepted the profile.
    public static void PrintResults(
        CandidateProfile candidateProfile,
        ExperienceResult experienceResult,
        UsageDetails? calculationUsageDetails,
        UsageDetails? profileUsageDetails)
    {
        PrintHeading("\nAccepted profile");
        PrintColoredLine(
            "── Profile 1 ──────────────────────────────",
            ConsoleColor.White);
        PrintColoredLine(
            "STATUS | Accepted. Tool execution, JSON schema, and source checks passed.",
            ConsoleColor.Cyan);
        string requirementResultString = candidateProfile.RequirementStatusString switch
        {
            "meets_minimum" => "Meets the minimum",
            "below_minimum" => "Below the minimum",
            _ => "Insufficient evidence"
        };
        Console.WriteLine($"REQUIREMENT RESULT | {requirementResultString}");
        Console.WriteLine($"MODEL CALLS | {ResumeAssistant.ModelCallCountInt} | CALCULATOR EXECUTIONS | 1");
        PrintUsage(
            "Calculator",
            calculationUsageDetails);
        PrintUsage(
            "Profile",
            profileUsageDetails);

        if (experienceResult.TotalMonthsInt is null)
        {
            PrintColoredLine(
                "EXPERIENCE | Unknown. A selected role has an incomplete date range.",
                ConsoleColor.DarkYellow);
        }
        else
        {
            Console.WriteLine($"EXPERIENCE | {experienceResult.TotalMonthsInt} full calendar months");
            foreach (WorkInterval workInterval in experienceResult.MergedWorkIntervals)
            {
                Console.WriteLine(
                    $"  {workInterval.StartDateOnly:yyyy-MM-dd} to " +
                    $"{workInterval.EndDateOnly:yyyy-MM-dd} (end excluded)");
            }
        }

        JsonSerializerOptions displayJsonSerializerOptions = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true
        };
        Console.WriteLine(JsonSerializer.Serialize(
            candidateProfile,
            displayJsonSerializerOptions));

        Console.WriteLine("Accepted citations");
        foreach (ProfileRole profileRole in candidateProfile.ProfileRoles)
        {
            PrintColoredLine(
                $"SOURCE | [{profileRole.SourceIdString}] {profileRole.EmployerString}",
                ConsoleColor.Cyan);
            Console.WriteLine(profileRole.HighlightString ?? "No achievement excerpt supplied for this role.");
        }
    }

    // Give the learner one concrete change to observe in the next run.
    public static void PrintTakeaway()
    {
        PrintHeading("\nWhat to take away");
        Console.WriteLine(
            "The application chooses the source roles, C# counts the months, and the model assembles the profile.\n" +
            "The checks establish consistency with the sample résumé. Read the excerpts to judge their usefulness.\n" +
            "Change the minimum in SampleData/requirement.json and predict the result before you rebuild and run.");
    }

    // Label empty selections explicitly so the same output works with any valid requirement.
    private static void PrintRoleIds(
        string labelString,
        List<ResumeRole> resumeRoles,
        ConsoleColor consoleColor)
    {
        string roleIdsString = resumeRoles.Count == 0
            ? "none"
            : string.Join(
                ", ",
                resumeRoles.Select(resumeRole => resumeRole.IdString));
        PrintColoredLine(
            $"{labelString} | {roleIdsString}",
            consoleColor);
    }

    // Keep missing provider measurements visible as unavailable.
    private static void PrintUsage(
        string labelString,
        UsageDetails? usageDetails)
    {
        PrintColoredLine(
            $"{labelString} provider tokens | input {usageDetails?.InputTokenCount?.ToString() ?? "unavailable"}, " +
            $"output {usageDetails?.OutputTokenCount?.ToString() ?? "unavailable"}",
            ConsoleColor.Gray);
    }
}
