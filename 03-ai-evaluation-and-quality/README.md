# AI Evaluation and Quality

Measure what changes when you switch a model or change how an application generates answers. Start with known cases and local checks, then compare text scores with facts and calibrate a model judge against human ratings.

## Learning objectives

- Compare a baseline and candidate model on the same prepared cases and inspect their failures, scores, and latency.
- Use F1 and GLEU scores to decide which changes to review, then check the underlying facts.
- Compare judge and human ratings for groundedness and relevance and inspect disagreements.

## Prerequisites

Use the .NET 10 SDK. Be familiar with fixed prompts, structured responses, and source evidence from the [Fundamentals module](../01-ai-application-fundamentals/README.md). The [Knowledge and Tool Integration module](../02-knowledge-and-tool-integration/README.md) gives context for reviewing retrieval-backed answers.

LLM Benchmarking needs distinct baseline and candidate chat models from the selected provider. LLM-as-a-Judge uses the configured chat model, and Text Similarity Evaluation runs locally with the supplied replies. Hybrid LLM Evaluation uses the selected provider's judge model setting for calibration. Its optional live benchmark also needs distinct baseline and candidate models. [Shared provider setup](../shared/shared/README.md#run) · [Hybrid model settings](04-hybrid-llm-evaluation/hybrid-llm-evaluation/README.md#run)

## Project sequence

| Project | What to inspect |
| --- | --- |
| [01. LLM Benchmarking](01-llm-benchmarking/llm-benchmarking/README.md) | Review the format, facts, evidence, and timing for two models answering the same cases. Compare individual failures with the aggregate results. |
| [02. Text Similarity Evaluation](02-text-similarity-evaluation/text-similarity-evaluation/README.md) | Check what happens when a correct paraphrase scores lower than a contradiction, or when the same words reverse who did the work. |
| [03. LLM-as-a-Judge](03-llm-as-a-judge/llm-as-a-judge/README.md) | Compare the judge's ratings with the human ratings. Read the source and answer when the ratings differ. |

## Cumulative project

Hybrid LLM Evaluation calibrates a judge on reviewed answers, then offers a live comparison on the same golden questions for both models. Inspect the local checks, similarity scores, and judge ratings behind the candidate's release decision. [04. Hybrid LLM Evaluation](04-hybrid-llm-evaluation/README.md)
