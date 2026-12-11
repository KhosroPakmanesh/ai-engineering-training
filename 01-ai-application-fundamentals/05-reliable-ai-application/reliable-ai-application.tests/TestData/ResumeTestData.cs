using System.Text.Json;
using Json.Schema;

internal static class ResumeTestData
{
    // Use the same copied résumé and requirement as the console app, with fresh records per test.
    public static Resume ReadResume()
    {
        return JsonSerializer.Deserialize<Resume>(
            File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "SampleData",
                "resume.json")))!;
    }

    public static Requirement ReadRequirement()
    {
        return JsonSerializer.Deserialize<Requirement>(
            File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "SampleData",
                "requirement.json")))!;
    }

    // One example holds an independently specified profile for the fictional source.
    public static string ReadProfileJson()
    {
        return File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory,
            "TestData",
            "profile.example.json"));
    }

    public static CandidateProfile ReadProfile()
    {
        return JsonSerializer.Deserialize<CandidateProfile>(ReadProfileJson())!;
    }

    public static JsonSchema ReadSchema()
    {
        return JsonSchema.FromText(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory,
            "profile.schema.json")));
    }

    // Only the HTTP response is scripted. The native client still reads the tool request and invokes C#.
    public static string ToolReply(
        string argumentsString = """{"roleIdStrings":["R1","R2","R3"]}""",
        int callCountInt = 1,
        string toolNameString = "CalculateExperience")
    {
        return JsonSerializer.Serialize(new
        {
            id = "tool-response",
            @object = "chat.completion",
            created = 0,
            model = "test-model",
            choices = new[]
            {
                new
                {
                    index = 0,
                    message = new
                    {
                        role = "assistant",
                        content = "I will call the calculator.",
                        tool_calls = Enumerable.Range(
                            1,
                            callCountInt).Select(indexInt => new
                        {
                            id = $"tool-{indexInt}",
                            type = "function",
                            function = new
                            {
                                name = toolNameString,
                                arguments = argumentsString
                            }
                        })
                    },
                    finish_reason = "tool_calls"
                }
            }
        });
    }

    // Return a model reply in the Chat Completions format used by both providers.
    public static string TextReply(
        string answerString,
        string finishReasonString = "stop")
    {
        return JsonSerializer.Serialize(new
        {
            id = "text-response",
            @object = "chat.completion",
            created = 0,
            model = "test-model",
            choices = new[]
            {
                new
                {
                    index = 0,
                    message = new
                    {
                        role = "assistant",
                        content = answerString
                    },
                    finish_reason = finishReasonString
                }
            }
        });
    }
}
