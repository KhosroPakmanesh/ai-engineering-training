using System.Text.Json;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace ResumeKnowledgeAssistant;

public static class ProfileTool
{
    public const string ToolNameString = "list_skills";
    public const string ProfileParameterString = "profileIdString";
    private const int ResultLimitInt = 4_096;

    // Start the repository's server as an independent, read-only MCP process.
    public static async Task<McpClient> ConnectAsync(
        string folderString,
        CancellationToken cancellationToken)
    {
        string serverPathString = Path.GetFullPath(Path.Combine(
            folderString,
            "Server",
            "mcp-server.dll"));
        if (!File.Exists(serverPathString))
        {
            throw new FileNotFoundException(
                "Build knowledge-grounded-ai-assistant to copy the résumé MCP server.",
                serverPathString);
        }

        Dictionary<string, string?> environmentStringsDictionary =
            StdioClientTransportOptions.GetDefaultEnvironmentVariables();
        environmentStringsDictionary["RESUME_MCP_ALLOW_WRITE"] = "false";
        var stdioClientTransport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "FictionalResumeServer",
            Command = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
            Arguments = [serverPathString],
            InheritEnvironmentVariables = false,
            EnvironmentVariables = environmentStringsDictionary
        });
        return await McpClient.CreateAsync(
            stdioClientTransport,
            cancellationToken: cancellationToken);
    }

    // Discovery confirms the expected server capability. The app supplies its own model-facing declaration.
    public static void ValidateDiscovery(IList<McpClientTool> mcpClientTools)
    {
        if (mcpClientTools.Count(mcpClientTool => mcpClientTool.Name == ToolNameString) != 1)
        {
            throw new InvalidDataException("The résumé server must advertise exactly one list_skills tool.");
        }
    }

    // Check the whole request before the native function can dispatch anything to the server.
    public static void Authorize(
        FunctionInvocationContext functionInvocationContext,
        string allowedProfileString)
    {
        if (functionInvocationContext.FunctionCount != 1 ||
            functionInvocationContext.Function.Name != ToolNameString ||
            functionInvocationContext.CallContent.Arguments is not { Count: 1 } argumentsDictionary ||
            !argumentsDictionary.TryGetValue(
                ProfileParameterString,
                out object? profileObject) ||
            !MatchesProfile(
                profileObject,
                allowedProfileString))
        {
            throw new InvalidDataException("Expected one list_skills request with only the original profile ID.");
        }
    }

    private static bool MatchesProfile(
        object? profileObject,
        string allowedProfileString)
    {
        return profileObject switch
        {
            string profileString => profileString == allowedProfileString,
            JsonElement { ValueKind: JsonValueKind.String } profileJsonElement =>
                profileJsonElement.GetString() == allowedProfileString,
            _ => false
        };
    }

    // Send only the authorized profile argument. No directory, write flag, or document reaches the server.
    public static async Task<CallToolResult> CallAsync(
        McpClient mcpClient,
        string profileIdString,
        CancellationToken cancellationToken)
    {
        return await mcpClient.CallToolAsync(
            ToolNameString,
            new Dictionary<string, object?>
            {
                [ProfileParameterString] = profileIdString
            },
            cancellationToken: cancellationToken);
    }

    // Accept only bounded JSON from the existing server's text reply.
    public static List<string> ReadSkills(CallToolResult callToolResult)
    {
        if (callToolResult.IsError == true ||
            callToolResult.Content is not [TextContentBlock textContentBlock] ||
            textContentBlock.Text.Length > ResultLimitInt)
        {
            throw new InvalidDataException("list_skills did not return a bounded, successful JSON result.");
        }

        List<string> skillStrings = JsonSerializer.Deserialize<List<string>>(textContentBlock.Text)
            ?? throw new InvalidDataException("list_skills must return a JSON list of skills.");
        if (skillStrings.Count > 24 ||
            skillStrings.Any(skillString => string.IsNullOrWhiteSpace(skillString) || skillString.Length > 80 ||
                skillString != skillString.Trim() || skillString.Any(char.IsControl)) ||
            skillStrings.Distinct(StringComparer.OrdinalIgnoreCase).Count() != skillStrings.Count)
        {
            throw new InvalidDataException("list_skills returned invalid, oversized, or repeated skills.");
        }

        return skillStrings;
    }

    // Assign the citation in application code so reply text cannot choose its own provenance.
    public static string GetSourceId(string profileIdString)
    {
        return $"mcp:{ToolNameString}:{profileIdString}";
    }
}
