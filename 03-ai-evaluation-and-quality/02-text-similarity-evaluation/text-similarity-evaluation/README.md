# Text Similarity Evaluation: one small experiment

Text similarity can help you find outputs that changed after a prompt update. This experiment scores saved replies to two fictional resume questions and compares the scores with a simple fact check. **Program.cs** loads, validates, scores, and ranks the replies. **TextSimilarityScorer.cs** calls Microsoft's F1 and GLEU evaluators, **AnswerFactChecker.cs** checks the expected claim, and **OutputPrinter.cs** presents the review order.

[Module 03 lesson sequence](../../README.md#project-sequence)

| Concept | What the experiment shows |
| --- | --- |
| Reference answer | A fixed sentence that answers the question using the resume. |
| F1 | A score from 0 to 1 that balances how many words in the reply and reference they share. |
| GLEU | A score from 0 to 1 that compares shared words and short sequences of words in the same order. |
| Fact check | A local phrase rule catches the fixture's known contradiction. |

Within each question, the source, reference, and fact rule stay fixed. Only the saved response text changes. The certification example compares an exact match, a correct paraphrase, and a contradiction. The training example compares “Elin trained Luca” and “Luca trained Elin.” The same words describe two different claims.

## Execution flow

The chart follows each reply through F1, GLEU, and the fact check. Each question has its own review queue. GLEU breaks ties when F1 assigns identical scores.

```mermaid
flowchart TD
    A["Program.cs<br/>Read both saved-answer fixtures"] --> B["SimilarityInputValidator.cs<br/>Check the references, rules, and answer IDs"]
    B --> C["TextSimilarityScorer.cs<br/>Compute local F1 against the reference"]
    C --> D["TextSimilarityScorer.cs<br/>Compute local GLEU against the same reference"]
    D --> E["AnswerFactChecker.cs<br/>Check the expected phrase and known contradictions"]
    E --> F{"More saved answers for this question?"}
    F -->|Yes| C
    F -->|No| G["Program.cs + OutputPrinter.cs<br/>Order by F1 and then GLEU and show the fact checks"]
    G --> H{"Another question?"}
    H -->|Yes| C
    H -->|No| I["OutputPrinter.cs<br/>Explain the scores and suggest an answer to change"]
```

The scoring stage passes each saved reply as a `ChatResponse`. It supplies the same reference through `F1EvaluatorContext` and `GLEUEvaluatorContext` and reads a `NumericMetric` from each evaluator. Both are in Microsoft.Extensions.AI.Evaluation.NLP, pinned to 10.11.0-preview.1.26513.7. The separate fact check looks for the expected phrase and flags listed contradictions, such as the reversed trainer and trainee.

## Run

Install the .NET 10 SDK and run from this folder:

```sh
dotnet run
```

In Visual Studio, select **text-similarity-evaluation** as the startup project. Build output includes `SampleData/SavedAnswers.json` and `SampleData/WordOrderAnswers.json`. Edit a source fixture and rebuild to try changes. Package restore may download the pinned Microsoft library. The application requires no provider setup and makes **zero model calls and HTTP attempts**.

## Understand the results

The console shows the source, question, and reference for each example. Answers with lower F1 appear first. When F1 ties, an answer with lower GLEU appears earlier.

| Saved reply | F1 | GLEU | Fact check |
| --- | --- | --- | --- |
| Certification paraphrase | 0.59 | 0.27 | Pass |
| Certification contradiction | 0.78 | 0.56 | Fail |
| Exact certification answer | 1.00 | 1.00 | Pass |
| Luca trained Elin | 1.00 | 0.40 | Fail |
| Elin trained Luca | 1.00 | 1.00 | Pass |

In the first example, the contradiction scores higher than the correct paraphrase on both metrics. In the second, F1 ties because every word matches. GLEU surfaces the reversed reply because fewer word sequences match. Read the source to verify who trained whom. The phrase check catches these specific contradictions and can miss a differently worded one.

## Learn by changing an answer

1. Rewrite the paraphrase while keeping the credential name and meaning.
2. Run again and compare both scores and the fact check.
3. Swap the names in an answer in `SampleData/WordOrderAnswers.json`. Compare how the scores and fact check respond.

[Next lesson · LLM-as-a-Judge](../../03-llm-as-a-judge/llm-as-a-judge/README.md)

## Files to read

```text
Program.cs                              Load, validate, score, rank, and present
SimilarityInputValidator.cs              Check source, reference, rules, and answer IDs
TextSimilarityScorer.cs                  Microsoft F1Evaluator and GLEUEvaluator
AnswerFactChecker.cs                     Local fixture-specific fact rule
OutputPrinter.cs                        Source, ranked inspection blocks, and takeaway
Types/                                  Input, saved answer, and score records
SampleData/SavedAnswers.json             One reference and three saved replies
SampleData/WordOrderAnswers.json         Two replies that reverse who trained whom
../../../shared/shared/ConsoleOutput.cs    Shared console format
../../../shared/shared/AiClientFactory.cs  Model connection used by the other projects
../../../shared/shared/.env.example        Shared settings template for model-backed lessons
```

## Tests

From the repository root:

```sh
dotnet test 03-ai-evaluation-and-quality/02-text-similarity-evaluation/text-similarity-evaluation.tests/text-similarity-evaluation.tests.csproj
```

The xUnit tests exercise both local evaluators and the phrase rule. They verify that a wrong reply can score higher than a correct paraphrase on F1. They also verify that reversing the names preserves F1, lowers GLEU, and fails the fact check. Tests make zero real API requests.

References: [Microsoft .NET NLP evaluators](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries#nlp-evaluators), [F1Evaluator](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.evaluation.nlp.f1evaluator), [GLEUEvaluator](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.evaluation.nlp.gleuevaluator), and [Microsoft Learn model evaluation](https://learn.microsoft.com/en-us/training/modules/model-catalog-evaluate/5-evaluate-performance).
