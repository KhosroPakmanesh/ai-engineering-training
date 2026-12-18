# AI Engineering Training

Learn AI engineering through small C#/.NET 10 experiments. Work through each module in order. Change an input, run a project, and inspect the result.

## Projects

Focused projects isolate one concept at a time. Each module ends with a cumulative project that combines its concepts in a practical application.

| Module | Focused projects in order | Cumulative project |
| --- | --- | --- |
| [01. AI Application Fundamentals](01-ai-application-fundamentals/README.md) | Prompt Engineering → Structured Output → Context Engineering → Function Calling | [Reliable AI Application](01-ai-application-fundamentals/05-reliable-ai-application/README.md) |
| [02. Knowledge and Tool Integration](02-knowledge-and-tool-integration/README.md) | Embeddings and Semantic Search → RAG and Vector Databases → Model Context Protocol | [Knowledge-Grounded AI Assistant](02-knowledge-and-tool-integration/04-knowledge-grounded-ai-assistant/README.md) |
| [03. AI Evaluation and Quality](03-ai-evaluation-and-quality/README.md) | LLM Benchmarking → Text Similarity Evaluation → LLM-as-a-Judge | [Hybrid LLM Evaluation](03-ai-evaluation-and-quality/04-hybrid-llm-evaluation/README.md) |
| [04. Agentic Systems](04-agentic-systems/README.md) | Concurrent → Sequential → Group Chat → Handoff → Magentic → Advanced Agent Patterns | [Hybrid Orchestration](04-agentic-systems/02-advanced-agent-patterns/08-hybrid-orchestration/hybrid-orchestration/README.md) |

Project numbering starts at 01 in each module. Each module README lists the prerequisites, the project links, and what to inspect in each experiment.

## Prerequisites

- The [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
- An API key for lessons that call a model. Text Similarity Evaluation and the MCP server run locally.

## Quick start

1. Create `shared/shared/.env` from [shared/shared/.env.example](shared/shared/.env.example).
2. Paste one settings block into `.env` and fill in the keys for the model roles your lesson uses. Check the lesson README for required features, such as function tools or JSON Schema. [Shared provider setup](shared/shared/README.md#run)
3. From the repository root, run the first project.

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

Use the current lesson links below for the source code and run instructions. If an article references an old folder name, use the corresponding current lesson path.

| Published article | Repository lesson |
| --- | --- |
| [Embeddings from Scratch](https://www.codewithkhosro.dev/blog/post/embeddings-from-scratch-understanding-semantic-search-with-c-and-microsoft-s-ai-libraries) | [`02-knowledge-and-tool-integration/01-embeddings-semantic-search`](02-knowledge-and-tool-integration/01-embeddings-semantic-search/embeddings-semantic-search/README.md) |
| MCP from Scratch, [Part 1](https://www.codewithkhosro.dev/blog/post/mcp-from-scratch-from-a-c-method-to-rest-mcp-and-an-ai-assistant-part-1-understanding-mcp-fundamentals-in-c) and [Part 2](https://www.codewithkhosro.dev/blog/post/mcp-from-scratch-from-a-c-method-to-rest-mcp-and-an-ai-assistant-part-2-integrating-mcp-with-microsoft-agent-framework) | [`02-knowledge-and-tool-integration/03-mcp-server`](02-knowledge-and-tool-integration/03-mcp-server/mcp-client/README.md) |
| [Comparing LLMs in Practice: Designing and Implementing a Benchmark](https://www.codewithkhosro.dev/blog/post/comparing-llms-in-practice-designing-and-implementing-a-benchmark) | [`03-ai-evaluation-and-quality/01-llm-benchmarking`](03-ai-evaluation-and-quality/01-llm-benchmarking/llm-benchmarking/README.md) |
| [When the Wrong Answer Scores Higher: Evaluating Text Similarity in Practice](https://www.codewithkhosro.dev/blog/post/when-the-wrong-answer-scores-higher-evaluating-text-similarity-in-practice) | [`03-ai-evaluation-and-quality/02-text-similarity-evaluation`](03-ai-evaluation-and-quality/02-text-similarity-evaluation/text-similarity-evaluation/README.md) |
| [LLM as a Judge in Practice: Designing and Calibrating an Evaluation System](https://www.codewithkhosro.dev/blog/post/llm-as-a-judge-in-practice-designing-and-calibrating-an-evaluation-system) | [`03-ai-evaluation-and-quality/03-llm-as-a-judge`](03-ai-evaluation-and-quality/03-llm-as-a-judge/llm-as-a-judge/README.md) |
| [Hybrid LLM Evaluation in Practice: From Evaluation Scores to Release Decisions (Part 1: Combining Complementary Evaluation Mechanisms)](https://www.codewithkhosro.dev/blog/post/hybrid-llm-evaluation-in-practice-from-evaluation-scores-to-release-decisions-part-1-combining-complementary-evaluation-mechanisms) | [`03-ai-evaluation-and-quality/04-hybrid-llm-evaluation`](03-ai-evaluation-and-quality/04-hybrid-llm-evaluation/hybrid-llm-evaluation/README.md) |

In the MCP articles' GitHub file links and commands, replace the `07-mcp-server/` prefix with `02-knowledge-and-tool-integration/03-mcp-server/`. Keep the rest of each path.
