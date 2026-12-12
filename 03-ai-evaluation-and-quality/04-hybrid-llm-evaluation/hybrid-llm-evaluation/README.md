# Hybrid LLM Evaluation: one small experiment

Hybrid evaluation combines code checks with ratings from an AI judge. This experiment compares two models answering questions about fictional résumés and decides whether the candidate meets the release requirements. **Program.cs** shows the stages, **LocalScorer.cs** checks the facts and compares the text, **JudgeRequest.cs** calls the two Microsoft evaluators, and **OutputPrinter.cs** shows the measurements and decision.

| Concept | What to inspect |
| --- | --- |
| Benchmark | The two models get the same questions, sources, instructions, generation settings, and answer schema. |
| Local checks | Check the JSON, required facts, known false phrases, exact values, and source quotes. F1 compares word overlap. GLEU also compares short sequences of words. |
| Judge calibration | Compare the judge's ratings with the reviewed ratings on eight saved answers. |
| Release gate | Follow the case evidence to Pass, Fail, or Human review required. |

The only planned change between benchmark requests is the answer model. Both models receive a shared instruction to answer from the résumé, give an exact quote, and return two nulls when the source lacks the information. Each request starts a new conversation. For example, “Elin trained Luca” and “Luca trained Elin” contain the same words. The relationship check catches the reversal even when F1 is perfect.

## Execution flow

Follow the arrows from top to bottom. The calibration branch uses saved answers. The benchmark branch makes fresh answers after calibration passes and the learner confirms the plan.

```mermaid
flowchart TD
    A["Program.cs + DatasetValidator.cs<br/>Load both fixtures, check the inputs, and prepare all prompts"] --> B["AnswerParser.cs + LocalScorer.cs<br/>Check the saved answers locally"]
    B --> C{"Did the learner confirm calibration?"}
    C -->|Yes| D["JudgeRequest.cs<br/>Rate the saved answers for groundedness and relevance"]
    D --> E{"CalibrationCalculator.cs<br/>Did calibration pass and did the learner confirm live calls?"}
    E -->|Yes| F["BenchmarkRequest.cs<br/>Ask both models each golden question"]
    F --> G["AnswerParser.cs + LocalScorer.cs<br/>Check every live reply"]
    G --> H["JudgeRequest.cs<br/>Rate the eligible replies on both criteria"]
    H --> I["QualityGate.cs + ReportWriter.cs + OutputPrinter.cs<br/>Decide, save, and inspect"]
    C -->|No| I
    E -->|No| I
```

Preparation finishes before the first paid request. The calibration fixture includes correct answers, a paraphrase, a negation, a relationship reversal, an irrelevant answer, and unsupported claims. Its editorial reference ratings and review notes are examples of a human review. The golden fixture has four answerable questions and two missing-information cases.

Groundedness receives the résumé excerpt and parsed answer. Relevance receives the question and parsed answer. Ratings, notes, reference answers, and scored fact lists stay local. The judge rates the deliberately wrong calibration answers so you can see which errors it overlooks. In the live benchmark, a correct abstention or a verified mandatory failure can be decided locally, so the app skips the two judge calls for that answer.

## Run

Install the .NET 10 SDK. Copy the [shared settings template](../../../shared/shared/.env.example) to `shared/shared/.env` and follow the [shared provider setup](../../../shared/shared/README.md#run). The selected provider needs its API key and a dedicated judge model ID. A live benchmark also needs a baseline and a different candidate model ID.

| Provider | Judge | Baseline | Candidate |
| --- | --- | --- | --- |
| OpenRouter | `OPENROUTER_JUDGE_MODEL` | `OPENROUTER_MODEL` | `OPENROUTER_COMPARISON_MODEL` |
| Gemini | `GEMINI_JUDGE_MODEL` | `GEMINI_MODEL` | `GEMINI_COMPARISON_MODEL` |

Choose generation models that accept Chat Completions, a JSON Schema response format, temperature 0.2, and a 768-token output limit through the selected provider. The judge must follow the two native rating prompts and accept an 800-token output limit. The models share the provider and credentials. [AiClientFactory.cs](../../../shared/shared/AiClientFactory.cs) supplies the clients.

From this application folder:

```sh
dotnet run
```

In Visual Studio, select **hybrid-llm-evaluation** as the startup project. Build output contains copies of the fixtures, prompts, and shared settings. Rebuild after editing the originals. Choose `CALIBRATE` for saved answers only or `BENCHMARK` to also plan a live comparison. Read the plan and type `RUN` to confirm calibration. After a passing calibration, a live comparison needs a second `RUN`. Each confirmation can send the fictional data to the selected API and incur charges.

| Stage | Maximum model calls | Maximum HTTP attempts |
| --- | ---: | ---: |
| Calibration | 16 | 48 |
| Live generation | 12 | 36 |
| Live judging | 16 | 48 |
| **Full run** | **44** | **132** |

Each model call has a 120-second deadline that includes retry waits. The shared policy allows two HTTP retries for temporary responses. The report counts model calls separately from SDK transport attempts, including retries. Failures for individual answers or criteria leave later observations available. An empty or cut-short generation is rejected and its captured text stays visible.

This lesson spaces Gemini HTTP attempts by model ID, including retries. The first attempt for each model can start immediately. `Program.cs` sets a five-second minimum gap for `gemini-3.5-flash-lite` and a thirteen-second gap for `gemini-3.1-flash-lite` and `gemini-3.8-flash`. Pacing waits count toward the request deadline and reported latency. With a thirteen-second gap, 16 calibration calls take at least three minutes and 15 seconds. Check your project’s current Gemini quota before running. On a tier with 20 daily requests for the judge, the 16 calibration calls leave four for live judging, which can use up to 16 more. Pacing helps with per-minute limits within one run. Other runs can still use the same project quota.

## Understand the results

Read the numbered question and answer blocks. Compare the source, raw reply, separate local measurements, and judge explanations. The timestamped `hybrid-evaluation-*.json` beside the executable keeps those observations, the safe model IDs, the loaded evaluator versions, the thresholds, and the decision reasons. The dataset fingerprints hash the fixture text. The generation fingerprint covers the ordered prompts, instructions, and schema. Per-call prompt fingerprints cover the effective chat messages and recorded generation options. The same configuration can still produce different model responses.

| Measurement | How to read it |
| --- | --- |
| JSON and shape | The whole reply must be JSON with one `answer` and one `quote`. Each field accepts a nonempty string or null. |
| Fact recall and forbidden phrases | Recall is the share of listed facts with a matching phrase in the parsed answer. Phrase checks cover reviewed wordings and can miss new phrasings or wider context. |
| Exact match | Closed-form values use the fixture's accepted spellings. Open answers compare with the reference for inspection. Missing cases pass with two nulls. |
| Evidence | The quote must appear exactly in the source. Reviewed anchors check whether it includes the expected passage. Read the quote to decide whether it supports the claim. |
| F1 and GLEU | Each compares the parsed answer text with the reference. Abstentions have no text similarity score. |
| Judge and usage | Valid ratings are whole numbers from 1 to 5. Missing, invalid, unavailable, and skipped ratings have separate statuses. N/A means a number was unavailable or inapplicable. |

Calibration reports exact agreement, within-one-point agreement, and mean absolute error across valid rating pairs. It shows availability against the full number of expected ratings. Each rubric needs full availability, at least 87.5% within one point, and a mean absolute error of 0.75 or less. A rating of 4 or 5 that exceeds the human groundedness rating on a flagged unsupported critical claim blocks calibration. Eight reviewed cases demonstrate the method. Production reliability needs a broader reviewed sample.

| Outcome | Meaning | Exit code |
| --- | --- | ---: |
| Pass | Calibration passed, the comparison completed, and the candidate met every applicable requirement, including judge ratings of at least 4. | 0 |
| Fail | A candidate answer broke a mandatory rule, such as a known forbidden claim, an incorrect abstention, or a quote absent from the source. | 1 |
| Human review required | Calibration or the benchmark was skipped or incomplete, a required rating was unavailable or below 4, or the local checks left a factual or evidence question. | 2 |
| Operational error | Setup, input validation, or report writing prevented a usable result. | 3 |

Low text similarity by itself leaves the decision unchanged. High judge ratings cannot clear a verified mandatory failure. Baseline results give context for the candidate decision. The full report preserves the separate measurements.

## Learn by changing a reviewed answer

1. Read the saved certification paraphrase and negation. Predict which reply will have higher text overlap and which one the source supports.
2. Run calibration. Compare F1, GLEU, the forbidden phrase check, the human review, and the judge's explanation.
3. Rewrite the paraphrase while keeping the credential and meaning. Review its two reference ratings, rebuild, and compare the saved reports.

## Files to read

```text
Program.cs                    Prepare, calibrate, benchmark, decide, and present
DatasetValidator.cs           Check both datasets and the saved review records
PromptPreparer.cs              Prepare generation prompts and fingerprints
BenchmarkRequest.cs            Native agent request and response checks
AnswerParser.cs                Separate JSON syntax from object shape
LocalScorer.cs                 Facts, exact match, evidence, F1, and GLEU
JudgeRequest.cs                GroundednessEvaluator and RelevanceEvaluator
JudgeRatingReader.cs           Validate the two numerical ratings
RequestBudget.cs               Bound and count calls and pace HTTP attempts
RequestPacer.cs                Enforce the minimum gap between attempts per model
CalibrationCalculator.cs       Agreement, availability, and serious overrating
QualityGate.cs                 Candidate release rules
ReportWriter.cs                Timestamped JSON report
OutputPrinter.cs               Request plans, inspection blocks, and takeaway
Types/                         Case, measurement, and report records
SampleData/                    Saved calibration answers and golden questions
Prompts/                       Shared instruction and response schema
../../../shared/shared/AiClientFactory.cs  Shared provider connection
../../../shared/shared/ConsoleOutput.cs    Console headings and colour
../../../shared/shared/.env.example        Baseline, candidate, and judge settings
```

## Tests

From the repository root:

```sh
dotnet test 03-ai-evaluation-and-quality/04-hybrid-llm-evaluation/hybrid-llm-evaluation.tests/hybrid-llm-evaluation.tests.csproj
```

The xUnit tests check the fixtures, parser, local scores, native requests over injected HTTP, rating validation, calibration, gates, retries, pacing, budgets, isolated failures, and saved results. The full-path test checks all 44 model calls at the transport boundary. Tests make **zero real API requests**.

References: [Microsoft .NET evaluation libraries](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries), [GroundednessEvaluator](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.evaluation.quality.groundednessevaluator), and [RelevanceEvaluator](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.evaluation.quality.relevanceevaluator).
