# LLM Benchmarking: one small experiment

A benchmark gives two models the same work so you can make a release decision from the results. This experiment compares a current model and a candidate on fictional resume questions with known answers. **Program.cs** loads, prepares, runs, and saves the comparison. **BenchmarkRequest.cs** constructs the agents and records raw replies. **BenchmarkScorer.cs** applies the local checks, **MetricsCalculator.cs** combines the results, and **OutputPrinter.cs** presents the cases and measurements.

[Module 03 lesson sequence](../../README.md#project-sequence)

| Concept | What you can inspect |
| --- | --- |
| Golden dataset | Twenty cases with known facts, examples of false claims, and questions whose answers are missing. |
| Controlled comparison | The same prepared questions, order, instructions, temperature, and output limit for both models. |
| Local evaluation | JSON syntax, the requested object shape, known facts, and source quotes. |
| Release decision | Case failures, response times, and request errors alongside the aggregate scores. |

Both models receive the same instruction to answer from the supplied resume and return one raw JSON object with `answer`, `facts`, and `quote`. The reply starts with `{` and ends with `}`. For example, Luca attended a Kubernetes workshop but has no listed certification, so the expected object has a null answer and quote and an empty fact list. The model is the only setting we change. Each question starts a fresh conversation.

## Execution flow

Read from top to bottom. Preparation validates all twenty fixtures even when the experiment uses only the first five. Prompts contain the resume and question. The answer key stays in the local scoring stage.

```mermaid
flowchart TD
    A["Program.cs<br/>Load GoldenCases.json"] --> B["DatasetValidator.cs<br/>Validate all cases"]
    B --> C["PromptPreparer.cs + SettingsReader.cs<br/>Prepare selected prompts and read both model IDs"]
    C --> D{"OutputPrinter.cs<br/>Did the learner type RUN?"}
    D -->|Yes| E["BenchmarkRequest.cs<br/>Send each prompt to the next model"]
    D -->|No| H["Exit before sending requests"]
    E --> F["AnswerParser.cs + BenchmarkScorer.cs<br/>Score returned answers locally"]
    F --> G["MetricsCalculator.cs<br/>Summarize attempts and scores"]
    G --> I{"Another model?"}
    I -->|Yes| E
    I -->|No| J["Program.cs + OutputPrinter.cs<br/>Save JSON and print comparison"]
```

BenchmarkRequest.cs uses `ChatClientAgent`, `ChatOptions`, `RunAsync`, and `AgentResponse` from the repository's Microsoft Agent Framework setup. It keeps raw assistant text, the finish reason, any reported token counts, and elapsed time. Timeouts, provider errors, and empty or cut-short replies become individual failed attempts. AnswerParser.cs separates valid JSON from a valid object shape. BenchmarkScorer.cs runs named rules with Agent Framework's `LocalEvaluator` and `FunctionEvaluator`.

## Run

Install the .NET 10 SDK. Configure the chat key, primary chat model, and comparison model in `shared/shared/.env`. The primary model is the baseline. Choose a different model from the same provider as the candidate. [Settings template](../../../shared/shared/.env.example) · [Shared provider setup](../../../shared/shared/README.md#run)

From this project folder, run:

```sh
dotnet run
```

In Visual Studio, select **llm-benchmarking** as the startup project. Builds copy the fixture and shared settings beside the executable. Edit the source files and rebuild to try changes. Review the model names and type `RUN` to send the fictional resumes and questions to the selected model API.

The default is **10 model calls** for five cases, normally 10 HTTP requests and up to **30 HTTP attempts** with retries. Choosing all twenty cases in Program.cs gives 40 model calls and at most 120 HTTP attempts. Both models use temperature 0.2 and an output limit of 768 tokens. Each call has a 120-second deadline that includes retry waits. Choose two models that accept those settings. Benchmark results describe the models as served by the configured provider. The seed is unset, so repeated runs can vary. Cost is reported as N/A.

## Understand the results

OutputPrinter.cs shows one summary block per model under `Model comparison` and one numbered block per case under `Case results`. The timestamped `benchmark-results-*.json` report in the executable folder keeps the raw answers, model IDs, generation settings, dataset hash, and ordered prompt hash. Hashes let you compare runs using the same data and instructions. A completed comparison with request failures saves its observations and exits with code 1. A low score by itself is a benchmark observation.

| Measure | How it is calculated |
| --- | --- |
| JSON and shape | The share of all attempts with valid JSON and with the three required fields and types, respectively. The parser reads the entire reply. Markdown code fences cause a JSON failure even when the object inside them is valid. |
| Required fact recall | Matched expected facts divided by all expected facts across the attempted cases. A failed or unscorable answer earns no facts. |
| Forbidden claims | Validly shaped replies containing a listed false phrase divided by all validly shaped replies. |
| Exact match | Correct closed-form answers, including expected nulls, divided by all attempted closed-form cases. |
| Evidence | All attempts with a correctly empty missing answer or an exact quote found in the resume, divided by all attempts. |
| Errors | Failed requests and empty or cut-short replies divided by all attempts. |
| P50 and p95 | Elapsed time at the 50th and 95th percentile among complete nonempty replies, using linear interpolation. These samples include HTTP retries and exclude local scoring time. |

N/A means a measure has no applicable observations. Exact fact checks compare literal values, ignoring letter case. A quote match shows where the text came from. Read the quote to decide whether it supports the claimed answer. With five cases, a single slow response can strongly affect p95.

## Learn by changing the comparison

1. Choose a baseline and candidate. Before running, write down which failures would block your release.
2. Compare the output for `certification-missing` and `incident-facts`. Inspect the raw answers when a model passes one check and fails another.
3. Set the case count in Program.cs to one and rerun twice. Compare each model's answers across the saved reports with the same prompt hash.

[Next lesson · Text Similarity Evaluation](../../02-text-similarity-evaluation/text-similarity-evaluation/README.md)

## Files to read

```text
Program.cs                              Load, prepare, confirm, request, score, and save
DatasetValidator.cs                     Check the full fixture before paid work
PromptPreparer.cs                        Shared instruction, prepared text, and prompt hash
BenchmarkRequest.cs                     Native Agent Framework request and response checks
AnswerParser.cs                         Separate JSON syntax from required object shape
BenchmarkScorer.cs                      Named local fact, evidence, and exact-answer checks
MetricsCalculator.cs                    Rates, denominators, and latency percentiles
OutputPrinter.cs                        Request plan, result blocks, and takeaway
Types/                                  Input, response, and report records
SampleData/GoldenCases.json              Twenty fictional regression cases
../../../shared/shared/AiClientFactory.cs  Shared chat client creation
../../../shared/shared/ConsoleOutput.cs    Console headings and colour
../../../shared/shared/.env.example        Baseline and candidate settings template
```

## Tests

From the repository root:

```sh
dotnet test 03-ai-evaluation-and-quality/01-llm-benchmarking/llm-benchmarking.tests/llm-benchmarking.tests.csproj
```

The xUnit tests validate the shipped dataset, reject duplicate IDs and invalid answer shapes, check evidence and missing facts, and verify rates on a three-case sample. Injected HTTP exercises the real agent request so the test can inspect both models' prompts and settings and confirm that a failed request earns no fact credit. Tests make zero real API requests.

References: [Agent Framework local evaluation](https://learn.microsoft.com/en-us/agent-framework/agents/evaluation#local-evaluators), [Agent Framework responses](https://learn.microsoft.com/en-us/dotnet/api/microsoft.agents.ai.agentresponse), and [Microsoft Learn model evaluation](https://learn.microsoft.com/en-us/training/modules/model-catalog-evaluate/5-evaluate-performance).
