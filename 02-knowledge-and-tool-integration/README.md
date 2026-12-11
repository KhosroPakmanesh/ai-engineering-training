# Knowledge and Tool Integration

Connect an AI application to source documents and tools outside its own process. First inspect how retrieval ranks documents. Then use retrieved passages as evidence for an answer and see how a separate program can expose a tool through a standard protocol.

## Learning objectives

- Compare semantic ranking with keyword matching over the same documents.
- Chunk and retrieve documents, check citations, and skip generation when evidence is insufficient.
- Discover and call tools over Model Context Protocol (MCP), with explicit limits on tool use and file writes.
- Choose document and tool evidence for the same answer, and check each citation before showing the result.

## Prerequisites

Be familiar with prompts, structured output, context selection, and function calling from the [Fundamentals module](../01-ai-application-fundamentals/README.md). Use the .NET 10 SDK and the [shared provider settings](../shared/shared/README.md#run). The search and RAG lessons need an embedding model. RAG also needs a chat model, and the MCP client needs a chat model with tool support. The cumulative lesson uses SQLite, an embedding model, and a chat model with tool and JSON Schema support. Docker is optional for the RAG lesson’s Qdrant exercise.

## Project sequence

| Project | What to inspect |
| --- | --- |
| [01. Embeddings and Semantic Search](01-embeddings-semantic-search/embeddings-semantic-search/README.md) | Compare the semantic and keyword rankings for the same query. Read the original text to judge whether a highly ranked result describes the work you asked about. |
| [02. RAG and Vector Databases](02-rag-vector-databases/rag-vector-databases/README.md) | Follow the retrieved passages into the prompt. Inspect the evidence checks, accepted citations, and the question that skips chat. |
| [03. Model Context Protocol](03-mcp-server/mcp-client/README.md) | Compare a direct MCP call with an agent-selected call. Follow discovery, argument checks, and the approved save between the client and the [separate server](03-mcp-server/mcp-server/README.md). |

## Cumulative project

Answer questions about a fictional developer with historical project notes and a maintained skills profile. Follow the evidence route, inspect which tool the application authorizes, and check the sources behind each accepted answer. [04. Knowledge-Grounded AI Assistant](04-knowledge-grounded-ai-assistant/README.md)
