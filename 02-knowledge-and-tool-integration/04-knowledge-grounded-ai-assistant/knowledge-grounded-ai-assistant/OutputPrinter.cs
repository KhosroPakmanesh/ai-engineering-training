using System.Text.Json;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using ResumeRag;

namespace ResumeKnowledgeAssistant;

public static class OutputPrinter
{
    // Introduce the two kinds of evidence before any provider requests.
    public static void PrintIntroduction(
        ProviderSettings embeddingProviderSettings,
        ProviderSettings chatProviderSettings,
        string storeString,
        List<SourceDocument> sourceDocuments,
        int chunkCountInt,
        int changedChunkCountInt,
        IList<McpClientTool> mcpClientTools)
    {
        ConsoleOutput.PrintHeading("Knowledge-Grounded AI Assistant");
        Console.WriteLine("Project notes describe Alex Morgan’s work. An MCP server keeps the skills profile.");
        Console.WriteLine("Watch how each question selects its evidence and which sources the answer can cite.");

        Console.WriteLine();
        foreach (SourceDocument sourceDocument in sourceDocuments)
        {
            ConsoleOutput.PrintColoredLine(
                $"SOURCE | {sourceDocument.FilenameString}",
                ConsoleColor.Cyan);
        }

        Console.WriteLine();
        ConsoleOutput.PrintColoredLine(
            $"INDEX | {chunkCountInt} passages | {changedChunkCountInt} new or changed\n" +
            $"        {storeString}",
            ConsoleColor.Gray);
        ConsoleOutput.PrintColoredLine(
            $"EMBEDDING | {embeddingProviderSettings.NameString} / {embeddingProviderSettings.ModelString}",
            ConsoleColor.Gray);
        ConsoleOutput.PrintColoredLine(
            $"CHAT | {chatProviderSettings.NameString} / {chatProviderSettings.ModelString}",
            ConsoleColor.Gray);
        string documentBatchString = changedChunkCountInt > 0 ? "1 document batch" : "0 document batches";
        ConsoleOutput.PrintColoredLine(
            $"EMBEDDING PLAN | {documentBatchString} | 1 question batch",
            ConsoleColor.Gray);
        ConsoleOutput.PrintColoredLine(
            $"LIMITS | {AiClientFactory.MaxRetries} HTTP retries per request | " +
            $"{AiClientFactory.RequestTimeoutSeconds} seconds per model run or batch",
            ConsoleColor.Gray);

        Console.WriteLine();
        foreach (McpClientTool mcpClientTool in mcpClientTools)
        {
            bool allowedBool = mcpClientTool.Name == ProfileTool.ToolNameString;
            string permissionString = allowedBool ? "allowed only on profile routes" : "blocked";
            ConsoleOutput.PrintColoredLine(
                $"MCP DISCOVERY | {JsonSerializer.Serialize(mcpClientTool.Name)} | {permissionString}",
                allowedBool ? ConsoleColor.Cyan : ConsoleColor.DarkYellow);
        }
    }

    // Some eligible questions may stop after the profile read if a required skill is missing.
    public static void PrintChatPlan(
        int answerCallsInt,
        int profileCallsInt)
    {
        Console.WriteLine();
        ConsoleOutput.PrintColoredLine(
            $"CHAT PLAN | Up to {profileCallsInt + answerCallsInt} calls after document checks " +
            $"({profileCallsInt} profile requests and {answerCallsInt} answers)",
            ConsoleColor.Gray);
        ConsoleOutput.PrintColoredLine(
            $"MCP PLAN | Up to {profileCallsInt} tool executions",
            ConsoleColor.Gray);
    }

    // Show the evidence route and let learners inspect why a candidate made it into context.
    public static void PrintQuestion(
        int questionNumberInt,
        AssistantQuestion assistantQuestion,
        PreparedAnswer? preparedAnswer)
    {
        ConsoleOutput.PrintColoredLine(
            $"\n── Question {questionNumberInt} ────────────────────────",
            ConsoleColor.White);
        ConsoleOutput.PrintColoredLine(
            $"QUESTION | {assistantQuestion.TextString}",
            ConsoleColor.Cyan);
        string routeString = assistantQuestion.EvidenceRoute switch
        {
            EvidenceRoute.Documents => "Project notes describe how a skill was used.",
            EvidenceRoute.Profile => "The maintained profile owns the recorded skills list.",
            _ => "The notes describe the work. The maintained profile supplies the listed skill."
        };
        Console.WriteLine($"ROUTE | {routeString}");
        if (preparedAnswer is null)
        {
            return;
        }

        for (int indexInt = 0; indexInt < preparedAnswer.CandidateRetrievedChunks.Count; indexInt++)
        {
            RetrievedChunk retrievedChunk = preparedAnswer.CandidateRetrievedChunks[indexInt];
            bool selectedBool = preparedAnswer.SelectedRetrievedChunks.Contains(retrievedChunk);
            ConsoleOutput.PrintColoredLine(
                $"\n  ── Candidate {indexInt + 1}",
                ConsoleColor.White);
            ConsoleOutput.PrintColoredLine(
                $"  SOURCE | {retrievedChunk.DocumentChunk.ChunkIdString}",
                ConsoleColor.Cyan);
            ConsoleOutput.PrintColoredLine(
                $"  COSINE | {retrievedChunk.ScoreDouble:F3}",
                ConsoleColor.DarkYellow);
            ConsoleOutput.PrintColoredLine(
                selectedBool ? "  CONTEXT | Included" : "  CONTEXT | Excluded",
                selectedBool ? ConsoleColor.Cyan : ConsoleColor.DarkYellow);
            Console.WriteLine($"  {JsonSerializer.Serialize(retrievedChunk.DocumentChunk.TextString)}");
        }
    }

    // A successful line follows the checked native result, so a discovery entry cannot look like an execution.
    public static void PrintToolResult(
        string profileIdString,
        int skillCountInt,
        UsageDetails? usageDetails)
    {
        Console.WriteLine();
        ConsoleOutput.PrintColoredLine(
            $"MCP RESULT | {ProfileTool.GetSourceId(profileIdString)} | {skillCountInt} skills",
            ConsoleColor.Cyan);
        PrintUsage(
            "Profile tool request",
            usageDetails);
    }

    // Usage can be absent, even when the request completed.
    public static void PrintUsage(
        string stageString,
        UsageDetails? usageDetails)
    {
        ConsoleOutput.PrintColoredLine(
            $"USAGE | {stageString} | input {usageDetails?.InputTokenCount?.ToString() ?? "unknown"} | " +
            $"output {usageDetails?.OutputTokenCount?.ToString() ?? "unknown"}",
            ConsoleColor.Gray);
    }

    // Print only answers that passed schema and evidence checks, or an explicit abstention.
    public static void PrintAnswer(
        GroundedAnswer groundedAnswer,
        string insufficientReasonString)
    {
        Console.WriteLine();
        if (groundedAnswer.StatusString == GroundedAnswer.InsufficientEvidenceString)
        {
            ConsoleOutput.PrintColoredLine(
                "STATUS | Insufficient evidence",
                ConsoleColor.DarkYellow);
            Console.WriteLine(insufficientReasonString);
        }
        else
        {
            ConsoleOutput.PrintColoredLine(
                "STATUS | Accepted",
                ConsoleColor.Cyan);
        }

        Console.WriteLine(JsonSerializer.Serialize(
            groundedAnswer,
            new JsonSerializerOptions
            {
                WriteIndented = true
            }));
        foreach (DocumentCitation documentCitation in groundedAnswer.DocumentCitations)
        {
            ConsoleOutput.PrintColoredLine(
                $"CITATION | Project notes | {documentCitation.SourceIdString}",
                ConsoleColor.Cyan);
        }

        foreach (ProfileCitation profileCitation in groundedAnswer.ProfileCitations)
        {
            ConsoleOutput.PrintColoredLine(
                $"CITATION | Maintained profile | {profileCitation.SourceIdString}",
                ConsoleColor.Cyan);
        }
    }

    // Let learners change one source and follow its effect on retrieval and the combined answer.
    public static void PrintTakeaway()
    {
        ConsoleOutput.PrintHeading("\nTakeaway");
        Console.WriteLine("The checks tie every displayed value to admitted text or to a successful MCP result.");
        Console.WriteLine("Read the matching excerpt to decide whether it answers the question.");
        Console.WriteLine("Remove the Docker paragraph from library-reservations.md. Try the combined question again.");
    }
}
