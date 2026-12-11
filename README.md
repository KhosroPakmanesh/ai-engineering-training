# AI Engineering Training

Learn AI engineering through small C#/.NET 10 experiments. Work through each module in order. Change an input, run a project, and inspect the result.

## Projects

Focused projects isolate one concept at a time. Cumulative projects combine the concepts in a practical application. The ten focused projects, Reliable AI Application, and Knowledge-Grounded AI Assistant are available. The cumulative project for Module 03 is planned.

| Module | Focused projects in order | Cumulative project |
| --- | --- | --- |
| [01. AI Application Fundamentals](01-ai-application-fundamentals/README.md) | Prompt Engineering → Structured Output → Context Engineering → Function Calling | [Reliable AI Application](01-ai-application-fundamentals/05-reliable-ai-application/README.md) |
| [02. Knowledge and Tool Integration](02-knowledge-and-tool-integration/README.md) | Embeddings and Semantic Search → RAG and Vector Databases → Model Context Protocol | [Knowledge-Grounded AI Assistant](02-knowledge-and-tool-integration/04-knowledge-grounded-ai-assistant/README.md) |
| [03. AI Evaluation and Quality](03-ai-evaluation-and-quality/README.md) | LLM Benchmarking → Text Similarity Evaluation → LLM-as-a-Judge | [Hybrid LLM Evaluation](03-ai-evaluation-and-quality/04-hybrid-llm-evaluation/README.md) |

Project numbering starts at 01 in each module. Each module README lists the prerequisites, the project links, and what to inspect in each experiment.

## Prerequisites

- The [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
- An API key from [OpenRouter](https://openrouter.ai/settings/keys) or [Google AI Studio](https://aistudio.google.com/apikey) for Gemini.

## Choose a suitable model

The AI Application Fundamentals projects need a chat model. Structured Output needs JSON Schema support, which lets you define the answer's fields and value types. Function Calling needs tool support so the model can request a C# function. Reliable AI Application uses both capabilities across two runs of one agent. Check each project's README for its settings and required model capabilities.

**OpenRouter:** Browse the [model catalog](https://openrouter.ai/models) and choose a text model. Check its [supported parameters](https://openrouter.ai/docs/guides/overview/models#supported-parameters): `temperature` and `max_tokens`, plus `structured_outputs` for structured output or `tools` and `tool_choice` for function calling. For structured output, also check `structured_outputs` in the model page's Providers section, as [support varies by endpoint](https://openrouter.ai/docs/guides/features/structured-outputs#model-support). Copy the full model ID, including its provider prefix, into `OPENROUTER_MODEL`.

**Gemini:** Browse the [model catalog](https://ai.google.dev/gemini-api/docs/models), open a text model, and check its capabilities for structured output or function calling as needed. Copy the model code into `GEMINI_MODEL`. These projects use Gemini's [OpenAI-compatible API](https://ai.google.dev/gemini-api/docs/openai), so check compatibility with the lesson's settings there.

For semantic search, choose an embedding model, which converts text into numbers for comparison. Use OpenRouter's **Embeddings** category or the [Gemini embeddings guide](https://ai.google.dev/gemini-api/docs/embeddings). Set `OPENROUTER_EMBEDDING_MODEL` or `GEMINI_EMBEDDING_MODEL` separately from the chat model.

## Quick start

1. Create `shared/shared/.env` from [shared/shared/.env.example](shared/shared/.env.example).
2. Set `AI_PROVIDER` to `openrouter` or `gemini`, then fill in that provider's values:

   | Provider | API key | Chat model | Embedding model |
   | --- | --- | --- | --- |
   | OpenRouter | `OPENROUTER_API_KEY` | `OPENROUTER_MODEL` | `OPENROUTER_EMBEDDING_MODEL` |
   | Gemini | `GEMINI_API_KEY` | `GEMINI_MODEL` | `GEMINI_EMBEDDING_MODEL` |

   Only the selected provider needs valid values. The AI Application Fundamentals projects, the MCP client, and LLM-as-a-Judge use the chat model. LLM Benchmarking also uses a second chat model configured with `OPENROUTER_COMPARISON_MODEL` or `GEMINI_COMPARISON_MODEL`. Semantic Search uses the embedding model. RAG and Knowledge-Grounded AI Assistant use both chat and embeddings. The assistant’s chat model needs both tool calling and JSON Schema support. Text Similarity Evaluation and the MCP server run locally without provider settings.

3. From the repository root, run the first project:

   ```sh
   cd 01-ai-application-fundamentals/01-prompt-engineering/prompt-engineering
   dotnet run
   ```

To try another project, run `dotnet run` from its application folder. In Visual Studio, open [AIEngineeringTraining.slnx](AIEngineeringTraining.slnx) and choose the application as the startup project.

Projects that call a model use the single `shared/shared/.env` file, which Git ignores. Builds copy the settings beside the executable, so rebuild after changing them. [Shared setup instructions](shared/shared/README.md#run) · [Provider connections](shared/shared/AiClientFactory.cs)

To check the solution without provider calls, run this from the repository root.

```sh
dotnet test AIEngineeringTraining.slnx --filter "Category!=Integration"
```

## Code linked from published articles

The original paths are available in the linked pre-migration snapshot. Use that snapshot if you want to run the article commands exactly as printed. To follow the current code, use the lesson paths below.

| Published article | Original GitHub path | Current lesson |
| --- | --- | --- |
| [Embeddings from Scratch](https://www.codewithkhosro.dev/blog/post/embeddings-from-scratch-understanding-semantic-search-with-c-and-microsoft-s-ai-libraries) | [`05-embeddings-semantic-search`](https://github.com/KhosroPakmanesh/ai-engineering-training/tree/6e2da49671223407c67d9de42019b987fc0434ba/05-embeddings-semantic-search) | [`02-knowledge-and-tool-integration/01-embeddings-semantic-search`](02-knowledge-and-tool-integration/01-embeddings-semantic-search/embeddings-semantic-search/README.md) |
| MCP from Scratch, [Part 1](https://www.codewithkhosro.dev/blog/post/mcp-from-scratch-from-a-c-method-to-rest-mcp-and-an-ai-assistant-part-1-understanding-mcp-fundamentals-in-c) and [Part 2](https://www.codewithkhosro.dev/blog/post/mcp-from-scratch-from-a-c-method-to-rest-mcp-and-an-ai-assistant-part-2-integrating-mcp-with-microsoft-agent-framework) | [`07-mcp-server`](https://github.com/KhosroPakmanesh/ai-engineering-training/tree/6e2da49671223407c67d9de42019b987fc0434ba/07-mcp-server) | [`02-knowledge-and-tool-integration/03-mcp-server`](02-knowledge-and-tool-integration/03-mcp-server/mcp-client/README.md) |

In the MCP articles' GitHub file links and commands, replace the `07-mcp-server/` prefix with `02-knowledge-and-tool-integration/03-mcp-server/`. Keep the rest of each path.
