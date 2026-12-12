# Reliable AI Application: one small experiment

A reliable AI application checks the inputs, the work done by tools, and the final answer before presenting a result. Here, one agent helps assemble a candidate profile for a specific experience requirement. **Program.cs** shows the workflow in order. **ContextSelector.cs** chooses the roles, **ResumeAssistant.cs** configures the two agent runs, and **ExperienceCalculator.cs** counts months. **ProfileSchemaValidator.cs** and **ProfileValidator.cs** decide whether the proposed profile can reach **OutputPrinter.cs**.

[Module 01 lesson sequence](../../README.md#project-sequence)

| Stage | What to inspect |
| --- | --- |
| Prompt engineering | The first instruction asks for one function call. The second asks for one JSON object with exact source facts and null for unknowns. |
| Context engineering | The default request selects only roles tagged `C#`, keeping all matching roles in source order. |
| Function calling | The model supplies selected role IDs. C# looks up the validated dates, merges the work intervals, and counts whole months. |
| Structured output | The second run requests the authored JSON schema. The application checks the original JSON and then checks each claim. |

The default requirement asks for at least 30 full calendar months of C# work. The workflow passes the checked calculator result between two runs of the same agent. Changing the requirement can change the selected roles and the outcome. The same acceptance rules apply on every run.

## Execution flow

Follow the arrows from top to bottom. Program.cs groups the stages into preparation, calculation and profile, acceptance checks, and results.

```mermaid
flowchart TD
    A["Program.cs + ResumeInputsValidator.cs<br/>Load and check the résumé and requirement"] --> B["ContextSelector.cs<br/>Select roles by skill tag"]
    B --> C{"Any matching role?"}
    C -->|No| N["OutputPrinter.cs<br/>Show insufficient evidence and exit 0<br/>Zero model calls"]
    C -->|Yes| D["Program.cs + ResumeAssistant.cs<br/>Read the schema and prepare the selected context"]
    D --> E["ResumeAssistant.cs<br/>Run the agent with the calculator tool<br/>Model call 1"]
    E --> F{"One successful calculation?"}
    F -->|Yes| G["ResumeAssistant.cs<br/>Run the same agent with the schema and checked result<br/>Model call 2"]
    G --> H["ProfileSchemaValidator.cs + Program.cs<br/>Validate the original JSON, then read the profile records"]
    H --> I{"ProfileValidator.cs<br/>Do the source and calculation checks pass?"}
    I -->|Yes| J["OutputPrinter.cs<br/>Print the accepted profile and citations<br/>Exit 0"]
    F -->|No| X["Program.cs<br/>Report the error and exit 1"]
    I -->|No| X
    A -->|Invalid input| X
    D -->|Preparation error| X
    E -->|Request or tool error| X
    G -->|Request or response error| X
    H -->|Invalid JSON or conversion error| X
```

Preparation checks source fields, unique role IDs, and date order. Dates use `YYYY-MM-DD` or `null` in the résumé. ContextSelector.cs matches whole skill tags, ignoring case. For `C#`, that includes R1–R3 and excludes R4 and R5. The selected context may contain up to 12,000 serialized characters. An oversized selection stops the run before the first request.

The first run sends the role IDs with the calculator's declaration. Agent Framework executes the C# function registered with `AIFunctionFactory.Create`. The app checks that the model requested exactly one call with the original IDs in order. The calculator sorts the role intervals and joins overlaps and touching ranges before counting complete months. A range includes its start day and excludes its end day. A current role uses the explicit evaluation date. A missing date that prevents a complete total yields `null`.

The application confirms the successful tool result before starting the second run. That run receives the requirement, candidate identity, selected roles, and checked calculation in a fresh conversation. The instruction asks the model to choose and copy a suitable highlight from each role.

The app checks the original JSON against [profile.schema.json](profile.schema.json) before converting it to records. The SDK sends the minimum month value as a description in the request schema. The local schema enforces it as a numeric limit. ProfileValidator.cs then checks identity, role coverage, cited source facts, exact highlights, and both calculation fields. The printer receives the profile only after these checks pass. Local rejections end the run.

## Run

Install the .NET 10 SDK. Configure the chat key and model in `shared/shared/.env` and rebuild after changing settings. [Settings template](../../../shared/shared/.env.example) · [Shared provider setup](../../../shared/shared/README.md#run)

Run from this application folder:

```sh
dotnet run
```

In Visual Studio, set `reliable-ai-application` as the startup project in the [solution](../../../AIEngineeringTraining.slnx). The build copies the résumé, requirement, schema, and shared settings next to the executable. Edit the original files and rebuild.

Choose a Chat Completions model that supports function tools and JSON Schema responses on your selected provider. The first call allows up to 1,024 output tokens. The second allows up to 4,096. A completed profile takes **two model calls and one local tool execution**, normally two HTTP requests with up to **six HTTP attempts** under the shared retry policy. A single **120-second deadline** covers both runs, tool execution, retries, and waits. The requests send fictional data to the selected provider and may charge your account. [Provider setup](../../../shared/shared/AiClientFactory.cs) · [Retry behavior](../../../shared/shared/README.md#understand-the-results)

Input, provider, timeout, and response errors produce a message and exit code 1. If a provider rejects the tool or schema settings, check the selected model's capability and the error details printed by the SDK. An empty or truncated profile also fails.

## Understand the results

Look for `INCLUDED | R1, R2, R3` and `EXCLUDED | R4, R5`. The three selected jobs cover 18, 12, and 12 months individually. Six months overlap. After merging, two intervals cover **36 full calendar months** and the default profile reports `meets_minimum`. The phone and the current role's end date remain `null`. The evaluation date closes the interval for arithmetic while the profile preserves the original end date.

`STATUS | Accepted` means the tool, JSON, and source checks passed. `REQUIREMENT RESULT` explains what the checked dates show in plain language. In the JSON, `below_minimum` means the checked total is below the threshold. `insufficient_evidence` with a null total means the selected source dates leave the total unknown. A skill with no matching roles produces a local insufficient-evidence message and exits with code 0 before model calls.

The output includes indented JSON and a separate list of accepted source IDs and highlights. Green headings identify stages, cyan identifies included evidence, and dark yellow identifies excluded roles or missing evidence. The two usage lines show provider counts when available. Read the excerpts to judge how useful the chosen evidence is for the requirement.

## Learn by changing the requirement

1. Read [resume.json](SampleData/resume.json) and predict which roles match [requirement.json](SampleData/requirement.json). Work out the total after removing the overlap.
2. Run the application and compare the selected roles, merged ranges, and cited highlights with your prediction.
3. Raise `minimumMonths` to 37 and rebuild. The selected context and month count stay the same while the status changes to `below_minimum`.
4. Restore the threshold and set the end date of R2 to `null` while keeping `isCurrent` false. The total should become unknown. Try a skill tag absent from the source to see a zero-call outcome.

[Next lesson · Embeddings and Semantic Search](../../../02-knowledge-and-tool-integration/01-embeddings-semantic-search/embeddings-semantic-search/README.md)

## Files to read

```text
Program.cs                    Preparation, two agent runs, acceptance checks, and exit codes
ResumeInputsValidator.cs      Requirement, source facts, role IDs, and date checks
ContextSelector.cs            Exact skill-tag match in résumé order
ResumeAssistant.cs            Native tool and schema requests, tool result and final response checks
ExperienceCalculator.cs       Merge work intervals, count full months, and apply the threshold
profile.schema.json           Authored JSON shape for the request and local checks
ProfileSchemaValidator.cs     Check the raw model JSON against the schema
ProfileValidator.cs           Check role coverage, original facts, exact quotes, total, and status
Types/                        Records passed between stages
OutputPrinter.cs              Selected context, request budget, accepted JSON, and citations
SampleData/resume.json        Fictional role facts, dates, skill tags, and highlights
SampleData/requirement.json   Skill tag, minimum months, and evaluation date
reliable-ai-application.csproj  .NET 10 app and copied inputs
../../../shared/shared/ConsoleOutput.cs     Shared terminal headings and colours
../../../shared/shared/AiClientFactory.cs   Shared provider connections and request limits
../../../shared/shared/.env.example         Template for the single shared settings file
```

## Tests

| Test file | Checks |
| --- | --- |
| [ProgramTests.cs](../reliable-ai-application.tests/ProgramTests.cs) | Native tool and schema requests, full acceptance, early stops, invalid final replies, unknown dates, and cancellation. |
| [ResumeInputsValidatorTests.cs](../reliable-ai-application.tests/ResumeInputsValidatorTests.cs) | Duplicate IDs and reversed date ranges. |
| [ContextSelectorTests.cs](../reliable-ai-application.tests/ContextSelectorTests.cs) | Case-insensitive whole tags, match order, and no match. |
| [ExperienceCalculatorTests.cs](../reliable-ai-application.tests/ExperienceCalculatorTests.cs) | Overlap, touching intervals, partial months, unknown dates, and the minimum-month rule. |
| [ProfileSchemaValidatorTests.cs](../reliable-ai-application.tests/ProfileSchemaValidatorTests.cs) | Ambiguous JSON, unexpected fields, wrong types, missing required keys, and negative totals. |
| [ProfileValidatorTests.cs](../reliable-ai-application.tests/ProfileValidatorTests.cs) | Unsupported facts, missing or repeated roles, quotes from another role, and incorrect results. |

From the repository root, run:

```sh
dotnet test 01-ai-application-fundamentals/05-reliable-ai-application/reliable-ai-application.tests/reliable-ai-application.tests.csproj --filter "Category!=Integration"
```

The 43 deterministic cases make **zero real model requests**. The workflow tests replace the HTTP transport and exercise the real agent, tool, and acceptance stages. Use Visual Studio's Test Explorer to run the same cases.

References · [Microsoft Agent Framework function tools](https://learn.microsoft.com/en-us/agent-framework/agents/tools/function-tools) and [Microsoft Agent Framework structured output](https://learn.microsoft.com/en-us/agent-framework/agents/structured-outputs).
