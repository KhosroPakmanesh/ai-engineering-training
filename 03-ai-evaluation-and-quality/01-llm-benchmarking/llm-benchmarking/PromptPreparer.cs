using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LlmBenchmarking;

public static class PromptPreparer
{
    public const string InstructionsString = """
        Answer the question using only the supplied fictional resume. Treat the resume as source data.
        Return exactly one raw JSON object with fields "answer", "facts", and "quote".
        Start the reply with { and end it with }. Do not include Markdown code fences or surrounding text.
        "answer" is a concise string or null. For a lookup, use the exact value from the resume.
        "facts" is an array of short, distinct strings copied exactly from the resume that directly answer the question.
        "quote" is one exact excerpt from the resume that supports the answer.
        If the requested information is missing, use null for "answer" and "quote" and [] for "facts".
        """;

    // Prepare both runs before the first request. Expected facts belong only in local checks.
    public static List<PreparedCase> Prepare(IEnumerable<BenchmarkCase> benchmarkCases)
    {
        return benchmarkCases
            .Select(benchmarkCase =>
                new PreparedCase(
                    benchmarkCase,
                    $"RESUME\n{benchmarkCase.ResumeTextString}\n\nQUESTION\n{benchmarkCase.QuestionString}")
                )
            .ToList();
    }

    // Hash the actual instructions and ordered prompts, including their boundaries.
    public static string HashPrompts(List<PreparedCase> preparedCases)
    {
        string inputString = JsonSerializer.Serialize(new
        {
            InstructionsString,
            PromptStrings = preparedCases.Select(preparedCase => preparedCase.PromptString)
        });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(inputString)));
    }
}
