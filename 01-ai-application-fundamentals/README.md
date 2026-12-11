# AI Application Fundamentals

Build a small model-backed application one decision at a time. Start with what you ask the model, then control the response format, the information it receives, and the work it can ask your code to perform.

## Learning objectives

- Compare prompts while keeping the source, model, and generation settings fixed.
- Check a structured answer against both a schema and its source.
- Measure what changes when the model receives a selected subset of the available context.
- Let the model request a C# function and check that the final answer uses its result.

## Prerequisites

You should be able to read a C# console program and run it with the .NET 10 SDK. Configure a chat model using the single shared settings file. Choose a model that supports JSON Schema for Structured Output and tools for Function Calling. [Shared setup and model selection](../README.md#choose-a-suitable-model)

## Project sequence

| Project | What to inspect |
| --- | --- |
| [01. Prompt Engineering](01-prompt-engineering/prompt-engineering/README.md) | Compare three summaries of the same resume. Check which facts each prompt preserves and whether the constrained response fits its word limit. |
| [02. Structured Output](02-structured-output/structured-output/README.md) | Follow the JSON from the model through schema validation, typed records, evidence checks, and normalization. |
| [03. Context Engineering](03-context-engineering/context-engineering/README.md) | Compare full and selected context for the same question. Inspect the input sizes, source coverage, and quoted evidence. |
| [04. Function Calling](04-function-calling/function-calling/README.md) | Compare the local calculation with the agent-mediated path. Verify that the calculator ran once and the answer cites its total. |

## Cumulative project

**Planned.** Reliable AI Application will bring prompt design, structured responses, selected context, and checked function calls into one application. [05. Reliable AI Application](05-reliable-ai-application/README.md)
