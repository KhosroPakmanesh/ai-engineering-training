# LLM-as-a-Judge: one small experiment

A judge model can rate answers after a retrieval change, including answers with several valid wordings. This experiment reviews four saved fictional resume answers from two imagined versions of a retrieval system. **Program.cs** prepares the cases and runs the judge. **JudgeRequest.cs** passes the saved inputs to the native evaluators, **JudgeScoreReader.cs** checks the returned ratings, and **OutputPrinter.cs** shows where the model and human ratings agree.

[Module 03 lesson sequence](../../README.md#project-sequence)

| Criterion | What you check |
| --- | --- |
| Groundedness | How well the source passage supports the claims in the answer. |
| Relevance | How directly the answer addresses the question. |
| Agreement | Whether a usable judge rating equals the prepared human rating for that criterion. |

The answers, source passages, questions, and reference ratings stay fixed. The two criteria examine different aspects of the same answer. For example, saying that Elin attended a workshop states a fact found in the source, while the question asks which certification she earned. The sample ratings show how a human reviewer might rate each answer. Replace them with your own review to calibrate the judge. Those ratings and notes stay local.

## Execution flow

The chart follows the saved answers from preparation to calibration. The criteria use the same judge model and run sequentially.

```mermaid
flowchart TD
    A["Program.cs<br/>Read saved answers, source passages, and human ratings"] --> B["JudgeCaseValidator.cs + JudgeRequest.cs<br/>Validate and prepare every case"]
    B --> C{"OutputPrinter.cs<br/>Did the learner type RUN?"}
    C -->|Yes| D["GroundednessEvaluator<br/>Send source and answer to judge"]
    C -->|No| H["Exit before sending requests"]
    D --> E["RelevanceEvaluator<br/>Send question and answer to judge"]
    E --> F["JudgeScoreReader.cs<br/>Read or flag each criterion rating"]
    F --> G{"More saved cases?"}
    G -->|Yes| D
    G -->|No| I["Program.cs + OutputPrinter.cs<br/>Save and inspect disagreements"]
```

The project uses Microsoft.Extensions.AI.Evaluation.Quality. Its `GroundednessEvaluator` receives the source through `GroundednessEvaluatorContext`. The lesson uses its context-only rubric so relevance can be examined separately. `RelevanceEvaluator` receives the question. Both use the saved answer as a `ChatResponse` and the configured client through `ChatConfiguration`. The results pair the judge ratings with the local human ratings and show the human review notes. Empty or cut-short judge replies and invalid ratings are recorded as unavailable. [Evaluator package](llm-as-a-judge.csproj)

## Run

Install the .NET 10 SDK. Copy the [shared settings template](../../../shared/shared/.env.example) to `shared/shared/.env` and configure the selected provider's chat model to use as a judge. Choose a model that accepts the evaluators' chat settings and returns their requested rating format. [Shared setup instructions](../../../shared/shared/README.md#run)

From this project folder:

```sh
dotnet run
```

In Visual Studio, select **llm-as-a-judge** as the startup project. Builds copy the fixtures and shared settings beside the executable. Rebuild after editing either source file. Type `RUN` after reading the request plan. The selected API receives fictional questions, source passages, and answers across the two criteria.

The four cases make **eight judge calls**, normally eight HTTP requests and up to **24 HTTP attempts** with shared retries. The application allows up to four cases. Each call has an 800-token output cap and the shared 120-second deadline. Candidate answers are already in the fixture. Only judge requests are made. Cost is shown as N/A.

## Understand the results

Each block shows the source, question, answer, human notes, and criterion ratings. `AGREES` means the human and judge chose the same integer from 1 to 5. `DIFFERS` directs you to the explanations. An unavailable rating is labelled `ERROR` and counted separately. Exact agreement uses usable ratings as its denominator. The timestamped `judge-results-*.json` report saves each comparison beside the executable. The application exits with code 1 if any rating is unavailable.

Use the 1-to-5 scale consistently when you review a new answer. A high groundedness rating means the source supports the answer's claims and covers the relevant facts. An answer that adds an unsupported claim belongs below the fully supported end of the scale. A high relevance rating means it addresses the question directly and sufficiently. A response can score differently on the two criteria. Agreement on four examples helps you inspect a judge's behavior on those examples. Use a broader reviewed sample before making release decisions.

## Learn by changing a saved answer

1. Read the source and question for `certification-candidate` or `incident-candidate`. Rate both criteria yourself.
2. Run the judge and compare its explanations with your ratings and the fixture notes.
3. Change one answer and its human ratings in `SampleData/CalibrationCases.json`. Keep the judge and other inputs fixed and compare the two saved reports.

[Next lesson · Hybrid LLM Evaluation](../../04-hybrid-llm-evaluation/hybrid-llm-evaluation/README.md)

## Files to read

```text
Program.cs                              Prepare cases, confirm, judge, and save
JudgeCaseValidator.cs                    Validate the case budget, text, and human ratings
JudgeRequest.cs                         Native evaluator requests and response checks
JudgeScoreReader.cs                      Check numeric ratings and surface evaluator diagnostics
OutputPrinter.cs                        Compare each rating and summarize agreement
Types/                                  Saved case, prepared inputs, and result records
SampleData/CalibrationCases.json         Four fictional answers with review notes
../../../shared/shared/AiClientFactory.cs  Shared chat client used as the judge
../../../shared/shared/ConsoleOutput.cs    Shared console format
../../../shared/shared/.env.example        Shared settings template
```

## Tests

From the repository root:

```sh
dotnet test 03-ai-evaluation-and-quality/03-llm-as-a-judge/llm-as-a-judge.tests/llm-as-a-judge.tests.csproj
```

The xUnit tests exercise the real Quality evaluators over injected HTTP. They check that each criterion sends one request with the intended inputs, the parsers read the returned ratings, and output cut off at the token limit, malformed ratings, and missing ratings fail the local checks. Tests make zero real API requests.

References: [.NET Quality evaluators](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries#quality-evaluators), [GroundednessEvaluator](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.evaluation.quality.groundednessevaluator), [RelevanceEvaluator](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.evaluation.quality.relevanceevaluator), and [Microsoft Learn model evaluation](https://learn.microsoft.com/en-us/training/modules/model-catalog-evaluate/5-evaluate-performance).
