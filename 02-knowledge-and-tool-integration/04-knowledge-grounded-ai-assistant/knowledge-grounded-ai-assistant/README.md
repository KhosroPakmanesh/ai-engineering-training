# Knowledge-Grounded AI Assistant: one small experiment

A knowledge-grounded assistant shows which facts support its answer. This experiment answers four questions about fictional developer Alex Morgan using project notes and a maintained skills profile. **Program.cs** shows the route through retrieval, tool execution, and answer checks. **AssistantAgent.cs** makes the native agent calls. **ProfileTool.cs** controls access to the MCP server, and **AnswerValidator.cs** checks the response before **OutputPrinter.cs** displays it.

[Module 02 lesson sequence](../../README.md#project-sequence)

| Question | What to inspect |
| --- | --- |
| Which part of the library reservation API used PostgreSQL? | Project notes explain how the skill was used. The answer cites the passage about book availability. |
| Which skills are listed in Alex’s maintained profile? | The `list_skills` result supplies the list in source order. |
| How did Alex use Docker, and how is it listed in the profile? | The project notes explain how Alex packaged the API. The profile confirms the recorded skill name. |
| Where did Alex use Kubernetes? | The supplied notes have no qualifying passage, so the question stops before chat. |

Every answer run uses the same instruction, schema, chat model, and generation settings. The question and evidence supplied to the model depend on the route declared in Program.cs. Each run starts a fresh conversation.

## Execution flow

Follow the arrows from top to bottom. Program.cs prepares the full set of questions before chat begins. The final stages repeat for each question.

```mermaid
flowchart TD
    A["Load and check inputs, chunk notes, and check index compatibility"] --> B["Discover tools on the read-only MCP server"]
    B --> C["Embed changed passages and update SQLite"]
    C --> D["Embed document questions and select bounded passages"]
    D --> E{"Missing required document evidence?"}
    E -->|Yes| J["Print insufficient evidence"]
    E -->|No| F{"Question requires profile evidence?"}
    F -->|Yes| G["Run the agent with the authorized list_skills function"]
    G --> K{"Expected skill evidence returned?"}
    K -->|No matching skill| J
    K -->|Yes| H["Request a JSON answer in a fresh run without tools"]
    F -->|No| H
    H --> I["Check schema, read records, and verify cited evidence"]
    I --> L["Print the checked answer or abstention"]
    G -->|Tool or request error| X["Print error and exit 1"]
    I -->|Invalid answer| X
```

The RAG lesson’s chunker keeps excerpts under 650 characters and allows 80 characters of overlap within a heading. Each chunk has an ID such as `library-reservations.md#chunk-02`. SQLite stores the text and normalized vector. The app embeds only new or changed passages and removes stale IDs. A compatible index reuses vectors for unchanged passages.

The same embedding model converts document questions to vectors. The app ranks candidates by cosine similarity, a measure of how closely two vectors point in the same direction. It considers the top three passages and admits a passage only when the score is at least 0.2, the named skill appears as a whole term in its text, and the serialized passage fits in the 2,400-character context budget.

The application reuses the [résumé MCP server](../../03-mcp-server/mcp-server/README.md) in a separate process with writes disabled. MCP discovery lists what the server offers. The model receives an application-owned declaration for `list_skills` on the two profile routes. Before sending a tool request over STDIO, the host checks the function name, that the turn requests exactly one call, and that its only argument is the approved profile ID. The agent sees the question and ID during this stage. The app verifies a matched native function call and successful MCP reply before using its skill list.

The answer run receives the admitted notes and checked profile values as JSON data. This run has no tools. The application rejects ambiguous or invalid JSON before conversion to records. A document citation needs a verbatim excerpt of at least 20 characters that names the skill. A profile citation must match the checked source ID and skill values. The combined answer requires both. An abstention has empty evidence arrays.

## Run

Install the .NET 10 SDK. Configure the chat and embedding models and their keys in `shared/shared/.env`. The chat model must support function calling and JSON Schema responses in separate requests. Rebuild after changing settings. [Settings template](../../../shared/shared/.env.example) · [Shared provider setup](../../../shared/shared/README.md#run) · [Provider connections](../../../shared/shared/AiClientFactory.cs)

From this application folder, run:

```sh
dotnet run
```

In Visual Studio, set **knowledge-grounded-ai-assistant** as the startup project in the [solution](../../../AIEngineeringTraining.slnx). The build copies the project notes, schema, shared settings, and MCP server beside the executable. SQLite creates `assistant-chunks.db` in the build output. If you change the embedding model or chunk settings, remove that generated index before rebuilding it.

With supporting retrieval and profile evidence, the default questions take **five chat calls and two local MCP reads**. There is one question embedding batch and, if passages have changed, one document embedding batch. That gives seven provider calls on a cold run and six on an unchanged run. Each call may be attempted up to three times under the shared HTTP retry policy. The cold-run ceiling is **21 HTTP attempts**. A 120-second deadline covers each model run or embedding batch and its retry waits. The profile run includes its tool execution. The profile run allows 1,024 output tokens. The answer run allows 2,048.

The provider receives fictional text and selected evidence and may charge for requests. The MCP connection itself is local. Missing evidence is a normal result. Input, provider, tool, validation, and cancellation errors print a message and exit with code 1.

## Understand the results

`MCP DISCOVERY` shows which advertised tools the application can expose. `MCP RESULT` appears after an authorized read succeeds. Each question shows its route. Document questions also show numbered candidates, cosine scores, excerpts, and which passages entered the context.

`STATUS | Accepted` means the JSON and evidence checks passed. The JSON shows the checked excerpts and skill values. The separate `CITATION` lines identify the project passage or the MCP profile result. `STATUS | Insufficient evidence` explains when the application or the answer run could find no support. `USAGE` shows token counts when the provider supplies them. The citation checks establish where values came from. Read the excerpts to decide how well they answer the question.

## Learn by changing a project note

1. Read [library-reservations.md](SampleData/Documents/library-reservations.md) and predict which passages support the PostgreSQL and Docker questions.
2. Remove the Docker paragraph, then run again. Check that the combined question stops after retrieval, while the profile-only question still uses MCP.
3. Restore the paragraph and run twice. Compare the document embedding plan before and after the index has the current notes.

[Next lesson · LLM Benchmarking](../../../03-ai-evaluation-and-quality/01-llm-benchmarking/llm-benchmarking/README.md)

## Files to read

```text
Program.cs                    Routes, indexing, retrieval, tool evidence, and answer checks
AssistantInputsValidator.cs   Project note and question checks before requests
AssistantAgent.cs             Native agent runs for tool use and structured answers
ProfileTool.cs                Read-only MCP connection, authorization, and result parsing
AnswerValidator.cs            Raw JSON checks and evidence validation
Types/                        Questions, evidence routes, citations, and answers
OutputPrinter.cs              Route, retrieval, tool, usage, and result inspection
answer.schema.json            Answer shape for the provider and local validation
SampleData/Documents/         Fictional project and handoff notes
knowledge-grounded-ai-assistant.csproj      .NET 10 app and copied inputs
../knowledge-grounded-ai-assistant.tests/  Deterministic workflow and boundary checks
../../../shared/shared/ConsoleOutput.cs     Shared terminal headings and colours
../../../shared/shared/AiClientFactory.cs   Shared provider connections and request limits
../../../shared/shared/.env.example         Template for the single shared settings file
```

## Tests

| Test file | Checks |
| --- | --- |
| [ProgramTests.cs](../knowledge-grounded-ai-assistant.tests/ProgramTests.cs) | All four routes, real SQLite ranking, local MCP, index reuse, request counts, and preparation failures. |
| [AssistantAgentTests.cs](../knowledge-grounded-ai-assistant.tests/AssistantAgentTests.cs) | Call authorization, rejected or missing tool calls, tool-free answers, truncation, and cancellation. |
| [ProfileToolTests.cs](../knowledge-grounded-ai-assistant.tests/ProfileToolTests.cs) | MCP error replies and invalid skill payloads. |
| [AnswerValidatorTests.cs](../knowledge-grounded-ai-assistant.tests/AnswerValidatorTests.cs) | Schema, duplicates, excluded or altered evidence, missing sources, and abstention. |

Run from the repository root:

```sh
dotnet test AIEngineeringTraining.slnx --filter "Category!=Integration"
```

These lesson tests make **zero real provider requests**. The workflow tests replace the HTTP transport and run the actual agent, SQLite index, and MCP server. Other tests exercise individual rules with local inputs.

References · [Microsoft Agent Framework function tools](https://learn.microsoft.com/en-us/agent-framework/agents/tools/function-tools) · [Microsoft Agent Framework structured output](https://learn.microsoft.com/en-us/agent-framework/agents/structured-outputs) · [Official MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk) · [MCP tools](https://modelcontextprotocol.io/specification/2025-11-25/server/tools)
