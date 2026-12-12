# Repository guidance for AI agents

Keep all repository rules in this file. The project creation skill is a short workflow that refers to this guide; do not copy rules into the skill or another guide.

## Curriculum organization

- Keep learning projects in one of the three numbered modules. Use the module READMEs to place a project in the learning sequence.
- Number lesson folders from 01 inside each module. Keep the application and test projects as siblings inside the lesson folder. Group their solution entries under the module and lesson.
- Use focused projects to teach one concept through a small, controlled experiment. Put a cumulative project at the end of each module to combine the concepts already introduced.

## Keep the learning goal visible

- The learning projects are small C#/.NET 10 console applications; shared is their common class library. Start by reading the project's README and source files.
- Use Microsoft Agent Framework and Microsoft.Extensions.AI types directly. Keep agent construction, ChatOptions, prompts, tools, and RunAsync visible in the lesson that uses them. Keep embedding and evaluation calls visible in the lessons that teach those concepts. Use AiClientFactory as the shared entry point for creating `IChatClient` and `IEmbeddingGenerator<string, Embedding<float>>` instances. Its constructor manually registers lightweight internal provider strategies. Only the selected strategy creates an SDK client. Keep each provider's name, configuration keys, endpoint, and provider-specific behavior in its own class. Share identical transport and wire-format behavior internally. Do not add custom request, response, schema, tool, deadline, or response-check facades around the framework.
- During plumbing changes, preserve existing prompts, sample data, model settings, request counts, return types, successful console output, and exported JSON formats unless the user requests a change.
- When adding a project, keep changes scoped to that project and the shared code, solution entries, and documentation it needs.
- Run projects directly with dotnet run. Keep application execution free of command-line arguments and offline or simulated API modes.
- For a comparison, state the variable being explored and keep all other inputs and settings fixed. For prompt comparisons, this includes the source data, model, and generation settings. Use independent conversations for each model call so earlier outputs do not affect later runs. Load and validate every comparison case and prepare all prompts before the first model request, so a later input problem cannot waste earlier calls.
- Use fictional sample data rich enough to demonstrate the lesson's constraints. For a summary limit, use source material longer than the permitted summary; choose its length for the lesson rather than applying a universal word count.
- Remove files made obsolete or redundant by the current change. Do not keep backups of abandoned implementations in the project or remove unrelated work.

## Keep files, methods, and types cohesive

Use the manually refactored learning applications as examples of the preferred coding style. The [structured output flow](01-ai-application-fundamentals/02-structured-output/structured-output/Program.cs) shows explicit processing stages, and the [selected context scoring](01-ai-application-fundamentals/03-context-engineering/context-engineering/ContextStrategies/SelectedContextStrategy.cs) shows straightforward control flow. Apply the preferences below to new code and scoped changes; preserve unrelated existing code and behavior.

- Give each file and class one clear responsibility. Prefer a focused class for a separately explainable lesson stage, such as input validation, context preparation, model requests, profile parsing, evidence validation, or normalization. Keep closely related details together within that responsibility.
- Make Program.cs and other orchestration methods show the lesson's stages in execution order, with explicit intermediate results. Call loading, preparation, requests, validation, normalization, and presentation stages directly where they apply, rather than hiding the whole experiment behind one convenience method.
- Give Program.cs a visible chapter structure. Use prominent comment banners for major phases, such as preparation, indexing, retrieval, and results. Add short numbered step comments within each phase, restarting at 1 for each phase. Match the layout of [the RAG experiment](02-knowledge-and-tool-integration/02-rag-vector-databases/rag-vector-databases/Program.cs) so readers can recognize the flow before reading individual statements.
- Keep separately meaningful checks and transformations visible as distinct calls. For structured output, show schema validation, conversion into records, evidence validation, and normalization in order. Preserve every check when separating stages; callers must complete the required sequence before accepting or presenting a result.
- Keep stage contracts predictable: request methods return raw model output, parsers produce typed records, validators check data and report failures, and normalizers return transformed records. Do not silently trim, deduplicate, or repair data inside a validator.
- Make validation ownership explicit. Validate inputs at the appropriate boundary, then let later stages rely on those checks. Avoid repeating the same semantic validation in loaders, calculators, and request methods. Validate newly introduced untrusted data separately, such as arguments supplied by the model.
- Choose error reporting according to whether checking can safely continue. Collect independent profile errors and report them together with their field paths. Stop immediately when a missing or invalid prerequisite makes later processing unsafe or meaningless.
- Extract meaningful stages into cohesive, clearly named methods. Keep the related details of one operation together when they are easiest to understand in one pass, such as reading headings, constructing sections, and checking IDs during document parsing.
- For grouped validation, make the main Validate method read as an ordered checklist of named rule methods, such as ValidateDocuments, ValidateQuestions, ValidateChunkSize, and ValidateOverlap. A rule method may contain only one condition when its name makes the checklist easier to scan. Keep each rule's related checks together and preserve the appropriate error collection or early-stop behavior.
- Outside these validation checklists, keep short, obvious operations inline when extracting them would add navigation without making the concept clearer. Avoid splitting a cohesive operation into many tiny private helpers. A direct file read does not need its own wrapper unless it adds a meaningful responsibility. Keep the application's learner-facing console presentation in its OutputPrinter as described below.
- Represent meaningful data passed between stages with named records and explicit inputs and results. Put each public record in its own file named after the record, even when several records are closely related. Use a Types/ folder when it helps navigation. Implementation details used by only one class may remain private.
- Use consistent folder casing. Use PascalCase for folders such as `SampleData`, `Prompts`, `Types`, `ContextStrategies`, and `TestData`, while keeping the existing project-folder naming convention.
- Use static classes for stateless operations. Keep per-call source text, errors, and other working state local, pass that state explicitly, or use a small instance created for one operation. Do not store an operation's mutable state in static fields.
- Always include the complete type name in names you own for variables, fields, constants, properties, and parameters, including loop and lambda parameters. Never omit, shorten, or abbreviate the type name. Use normal C# casing and add a descriptive role prefix or suffix when useful: `SourceDocument sourceDocument`, `PreparedAnswer preparedAnswer`, `ProviderSettings embeddingProviderSettings`, and `IChatClient answerIChatClient`. This rule applies to application code, shared code, and tests for all future new or changed code; keep a scoped refactor within the requested projects.
- For collections, retain the complete element type name and pluralize it: `List<DocumentChunk> documentChunks`, `List<RetrievedChunk> candidateRetrievedChunks`, and `List<RetrievedChunk> selectedRetrievedChunks`. Do not replace the type with vague names such as `documents`, `chunks`, `items`, or `passages` when those names hide the actual element type. Keep the full generic type identifier for other generic objects, such as `GeneratedEmbeddings<Embedding<float>> questionGeneratedEmbeddings`.
- For primitive values, include the complete C# type keyword with normal casing, such as `string answerString`, `int chunkSizeInt`, `double minimumScoreDouble`, and `bool includedBool`. Nullable types use the same type name. Keep externally defined SDK members and protocol fields unchanged. Preserve existing serialized field names with explicit JSON names or projections when renaming code members.
- Use clear English names from the learning task for methods, such as SelectContext or CheckEvidence. Name methods for the action and result they actually provide.
- Prefer explicit C# types for meaningful intermediate results and stage boundaries so a learner can see what each step produces. Use var when the type is obvious from a local construction and it does not hide an important result type.
- Prefer straightforward foreach loops and if/else branches when scoring or validation has several decisions. Use simple LINQ for clear filtering, projection, ordering, and deduplication; avoid nested conditional expressions or compressed expressions that make the rules harder to follow.
- Prefer block-bodied methods with explicit return statements, even for short methods. Use braces for control-flow bodies, including single-statement guards and loops. Separate logical operations with blank lines. Keep existing primary constructors and `using` and `lock` styles, including using declarations. Simple expression-bodied properties and short expression lambdas may remain.
- Keep expressions required by Entity Framework query translation, expression trees, attributes, or initializers. Wrap them for readability rather than replacing them with statements or helpers that change their meaning or execution.
- Prefer ordinary namespace imports. Use type or namespace aliases and `global::` only to resolve an actual name ambiguity. Remove imports only when compiler or semantic evidence establishes that they are unused. Preserve extension-method resolution, directives, comments, and constant values such as `nameof` when changing imports.
- Use the root `.editorconfig` for mechanical formatting and apply it with `dotnet format whitespace . --folder` from the repository root. Folder mode includes optional source files such as AlternativeProgram.cs and does not restore packages. In method and constructor declarations and calls with multiple parameters or arguments, put each parameter or argument on its own line, starting the first on the line after the opening parenthesis. Keep the closing parenthesis after the last entry when readable. This also applies to primary constructors and parenthesized lambdas with multiple parameters. Put each member of an object, anonymous-object, or record `with` initializer on its own line, including nested initializers. Empty lists and simple single-parameter declarations or single-argument calls may stay compact. The 120-character setting is a readability target; long strings, URLs, and syntax that cannot be split safely may exceed it. Put long fluent query steps on separate lines. Do not pad unrelated declarations into aligned columns. The built-in formatter preserves parameter and argument wrapping rather than choosing it automatically.
- Apply the same one-argument-per-line layout to attributes with multiple arguments, such as test `InlineData` and `Trait` attributes.
- Default to List<T> for new collection properties, intermediate results, and collection inputs or outputs in the learning code. Do not convert a list to an array merely because construction is finished. Reuse an existing collection when it already represents the required result; avoid ToList() or collection spreading that merely copies an already suitable collection unless an independent copy is needed. Use IEnumerable<T> for enumeration-only inputs and other collection types when their semantics or a required API justify them. Preserve existing return types during unrelated changes.
- Use named constructor arguments when a record or result has many fields, especially measurements and comparison reports. Keep short, obvious constructions positional when field meanings are easy to follow.
- Represent visibly different experiment strategies with clearly named methods or classes so the caller states which behavior it selects. Keep the number of strategy classes proportional to the lesson; do not introduce an interface or hierarchy solely to separate two simple operations.
- Keep provider configuration and connection behavior in shared/. Use native cancellation and response checks in each lesson, and print native exception messages in the application entry point.
- Order methods from overview to detail: put the entry point or main orchestration method first, arrange its helpers in call order, and place a helper used by only one method immediately below its caller. Put helpers shared by several methods after the main stages. Keep related overloads together, with the main implementation before convenience overloads; complete the overload group before its helpers. Put static methods after instance methods within the same visibility group while keeping caller/helper groups together. Preserve existing order when there is no meaningful workflow distinction; do not alphabetize methods.
- Use fields and constants, then properties, constructors, and methods. Keep configuration at the top. Separate class-member groups with blank lines rather than section labels or `#region` groups; retain the execution-phase banners inside Program.cs. When reordering existing members, move each complete declaration with its comments without changing its signature, body, or calls. Preserve the relative evaluation order of field and property initializers and any layout-sensitive members, even when that requires keeping their existing positions.
- Keep formatting changes within their existing owners. Do not rename symbols, extract helpers, introduce abstractions, or reorganize folders merely to format code. Preserve strings, prompts, settings, outputs, validation, cancellation, error handling, statement order, side effects, and resource lifetimes. Preserve multiline literal contents, including their line endings; use file-specific editor line-ending exceptions when needed so formatting cannot change string values. Check syntax and compiler results as well as whitespace; formatting checks alone do not prove behavior.
- Add a layer, interface, generic helper, or dependency only when it has a clear purpose in the lesson. Keep the number of files and methods proportional to the concepts being taught.
- Add a brief comment before each meaningful stage or method to explain its purpose, the lesson, or a non-obvious decision. Comments explain why; method names explain what. Keep obvious statements readable without repeating them in comments.
- Write comments for a beginner, using short sentences and familiar words. Explain the reason or rule in concrete terms from the project: prefer "an exact quote from the resume" to "a source span." Explain a technical term briefly when it is needed. Keep comments accurate about the code's behavior, limits, and model-call counts, and update them when the code changes. Apply this to application code, shared helpers, and tests.
- Apply these conventions throughout the learning applications, shared library, and tests. Organize the code so learners can understand the main flow without first learning a plumbing framework.

## Make console output part of the lesson

- Create an `OutputPrinter.cs` in every learning application, using a stateless `public static class OutputPrinter`. Keep each lesson's explanations and result formatting in its own printer. Use the [semantic-search printer](02-knowledge-and-tool-integration/01-embeddings-semantic-search/embeddings-semantic-search/OutputPrinter.cs) as an example.
- Introduce the concept, source inputs, and what the learner should observe. For a comparison, explain what changes and what stays fixed. For model-backed lessons, show the provider, model, exact model-call plan, and HTTP retry limit without exposing credentials. Read retry limits from `AiClientFactory.MaxRetries`. For local-only lessons, state that the exercise makes zero model calls.
- Present results with clear labels and explain measurements, missing values, and check results in plain language. Finish with a short takeaway, the checks' practical limits, and a concrete input the learner can change. Keep statements accurate when a check fails or a provider omits usage; do not invent measurements, declare relevance, or imply that every result passed.
- Present results in structured inspection blocks. Give each question or result a clear heading, number candidates and answers from 1, and restart candidate numbering within each question. Use consistent repeated field labels, such as SOURCE, COSINE, CONTEXT, QUESTION, and STATUS where they fit the lesson. Show accepted citations in a separate list so readers can match each reference to its source passage.
- Accept existing typed results and measurements through explicit method parameters. Keep input loading, settings reads, model requests, calculations, validation, normalization, file saving, and exit-code decisions in their responsible stages. JSON serialization for display belongs in the printer; preserve its existing options and format.
- Call clearly named methods such as `PrintIntroduction`, `PrintResults`, and `PrintTakeaway` at the relevant stages in Program.cs or the stage owner. Request and tool methods may call their lesson's printer for progress details and redacted execution logs. Keep native exception handling and `Console.Error` messages in the application entry point.
- Reuse [shared/shared/ConsoleOutput.cs](shared/shared/ConsoleOutput.cs) for headings and coloured lines. This small static helper owns terminal formatting only; do not add a base-class hierarchy or shared lesson explanations. Restore the original colour in `finally`, skip colour changes for redirected output, and use text labels so colour is never required to understand the result.
- Use consistent colour roles: green for phase headings, white for block dividers, cyan for questions, source IDs, and included evidence, dark yellow for scores, exclusions, and insufficient evidence, and grey for provider details, usage, and saved paths. Keep source passages and model answer text in the terminal's default colour.
- Preserve model answers, reported values, required checks, prompts, settings, request counts, and exported JSON formats when moving presentation code. Explain the output stage in the README's execution flow, results section, and file list. Console wording and trivial formatting helpers do not need dedicated test files; run the existing checks affected by the change.

## Create a project from a description

Use the repository-local [create-learning-project skill](.agents/skills/create-learning-project/SKILL.md) when a user provides a project description and asks for a new learning project. The skill reads this guide and the existing projects before implementing the description.

- Use the user's explicit project requirements to define the behavior. Identify the concept the learner should observe, the input they can change, and the output they should inspect.
- Use existing conventions for unspecified routine details. Clarify missing information when it changes the learning objective or required behavior.
- Before implementing, read the README and source of the existing project closest to the learning concept. Inspect [the solution](AIEngineeringTraining.slnx) and [shared tests](shared/shared.tests/AiClientFactoryTests.cs) alongside the shared plumbing described below.

Example request: `$create-learning-project Implement a small project demonstrating tool calling with a fictional resume.`

## Put reusable plumbing in shared/

- shared/ is at the repository root, beside the numbered module folders.
- Follow the same layout as the learning projects: shared/shared/ contains the class library and shared/shared.tests/ contains its xUnit tests.
- Read shared/shared/SettingsReader.cs and shared/shared/AiClientFactory.cs before changing configuration or provider selection. Read the corresponding strategy and common transport code in shared/shared/Providers/ before changing provider options, metadata handling, or HTTP retries. Read the lesson's own request method before changing its native deadline or response checks.
- Reuse internal provider utilities when several providers need the same connection or wire-format behavior. Small native cancellation and response checks may be explicit in each lesson; do not hide them behind another framework facade.
- Keep lesson-specific prompts, data types, selection rules, schemas, and validation in their own project.
- shared/shared.tests/ mirrors the shared source files: AiClientFactoryTests.cs checks strategy selection, native requests, schemas, tool metadata, independent calls, errors, and cancellation; SettingsReaderTests.cs checks selected-provider configuration; ProviderSettingsTests.cs checks safe descriptions; and Providers/AiRetryPolicyTests.cs checks the internal retry policy through the SDK pipeline. Keep lesson response checks, native cancellation, tool budgets, and evidence checks in the lesson's counterpart tests.

## Use one credentials file

- The only source configuration is shared/shared/.env. Create it from shared/shared/.env.example.
- Select `AI_PROVIDER=openrouter` or `AI_PROVIDER=gemini`. Use OPENROUTER_API_KEY and OPENROUTER_MODEL for OpenRouter chat, or GEMINI_API_KEY and GEMINI_MODEL for direct Gemini chat. The selected provider also has settings for embedding, comparison, and judge models. Require only the key and model roles the lesson uses. An absent AI_PROVIDER defaults to OpenRouter for existing settings files. Never create another project-local .env or hardcode credentials. [Settings template](shared/shared/.env.example)
- Never print credentials, include them in examples, or commit shared/shared/.env. It is ignored by Git.
- shared.csproj copies its .env to build output, and project references carry that file into executable and test output. Read that copy through SettingsReader using AppContext.BaseDirectory. Use ReadSettingsAsync for a single chat or embedding model, ReadComparisonSettingsAsync for a baseline and candidate pair, or ReadConfigurationAsync to resolve the required roles from one settings snapshot.
- Rebuild after editing shared/shared/.env. Preserve the selected model unless changing it is part of the user's request.
- Requests send prompts and document excerpts to the selected remote service: OpenRouter and its upstream provider, or Google's Gemini API through its OpenAI-compatible endpoint.

## Add a new project

Use existing pinned package versions when suitable. Check official documentation and installed APIs when a required SDK operation is uncertain.

1. Create a lesson folder inside its module that matches the project concept, with one console application and, when requested, one xUnit test project. Match the application name to its project folder and name the test assembly `<application-name>.tests`. Use net10.0, nullable reference types, and pinned package versions.
2. Add the application and any requested test project to AIEngineeringTraining.slnx.
3. Reference the shared class library. Do not link its source files into individual projects or add virtual shared folders. For an application three directories below the repository root, include:

```xml
<ItemGroup>
  <ProjectReference Include="../../../shared/shared/shared.csproj" />
</ItemGroup>
```

4. Copy the new project's input files to its build output. Resolve inputs from AppContext.BaseDirectory so dotnet run, Visual Studio, and tests use the same files.
5. In the lesson's test project, reference the application. Shared plumbing tests belong in shared.tests:

```xml
<ItemGroup>
  <ProjectReference Include="../project-name/project-name.csproj" />
</ItemGroup>
```

6. Use the native API that matches the experiment. Keep provider SDK setup and compatibility inside the internal strategies. Preserve pinned dependency versions and the selected provider and model. Report native errors without an SDK-specific catch in lesson code.
   - For agent runs, use AiClientFactory.CreateClient for a disposable IChatClient. Construct ChatClientAgent and ChatOptions in the lesson. Declare the name, instructions, temperature, output limit, and any ChatResponseFormat.ForJsonSchema or tools created with AIFunctionFactory.Create. Call RunAsync directly and read AgentResponse and UsageDetails. Reject ChatFinishReason.Length and empty final assistant text before accepting an answer. When presenting the answer from a tool conversation, use its final assistant text.
   - For embeddings, use AiClientFactory.CreateEmbeddingGenerator for a disposable `IEmbeddingGenerator<string, Embedding<float>>`. Call GenerateAsync in the lesson, read the returned embeddings and usage, and check the vectors before normalization and scoring.
   - For model judging, pass the IChatClient from AiClientFactory.CreateClient to the Microsoft evaluator through ChatConfiguration. Keep the criteria, evaluator calls, and rating checks in the lesson. For local evaluation, pass the supplied replies directly to the local evaluator.
7. Validate inputs before making API requests and declare the output limit for text generation in the experiment source. Internal Providers/AiRetryPolicy allows at most two HTTP retries on 408, 429, 500, 502, 503, or 504. Create one native linked CancellationTokenSource for the complete agent operation, embedding batch, or model evaluator request. Call CancelAfter with AiClientFactory.RequestTimeoutSeconds, the common 120-second limit. Pass that token through every model turn, tool, and retry wait in the operation. Do not restart the deadline per turn or add a lesson retry loop. Use AiClientFactory.MaxRetries when displaying the retry limit, and document model calls separately from maximum HTTP attempts. Keep exact lesson-specific model and tool budgets explicit because a framework iteration limit alone may not enforce them.
8. Create the application's `OutputPrinter.cs` using Make console output part of the lesson. Reuse `shared/shared/ConsoleOutput.cs` for terminal formatting.
9. When tests are requested, follow the testing guidance below.
10. Follow the README format below.
11. Follow the verification guidance under Check changes.

## Keep tests small and meaningful

- Keep the suite focused on lesson requirements and failures that affect correctness, evidence, request costs, or important limits. Cover useful successful results and representative failures; do not pursue exhaustive input combinations or line coverage.
- Follow testing best practices in concrete terms: arrange a clear input, exercise one observable rule, and assert its expected result or failure. Choose expectations from the requirement or a known fixture; do not calculate expected values by calling the production method being tested.
- Show test phases with visible `// Arrange`, `// Act`, and `// Assert` comments, separated by blank lines. Keep the action and assertions easy to find; prefer straightforward duplication to inheritance or helpers that hide them. When an exception assertion performs the action, label the combined phase `// Act` followed by `// Assert` without executing the action twice. Tests that have no separate setup may begin with `// Act`.
- Keep one class per test source file, including fixtures, fakes, and test-only handlers. Preserve nested test-double names and visibility when separating them by using a partial containing test class; the containing declaration only preserves the existing nesting. Keep small shared fixture readers in TestData as described below.
- For each production file with meaningful tests, create a counterpart named <source-file-name>Tests.cs in the test project and mirror its relative folder path. For example, ContextStrategies/SelectedContextStrategy.cs maps to context-engineering.tests/ContextStrategies/SelectedContextStrategyTests.cs. Match the test class name to its file and keep its assertions focused on that production file's behavior. Do not collect unrelated component tests in a project-wide test file.
- Choose which behavior needs testing before creating test files. Records with no behavior, trivial wrappers, console wording, and private helpers do not each need a test or an empty counterpart file. Exercise private helpers through observable behavior.
- Keep small shared fixture readers in TestData/ when several counterpart files need the same copied inputs. Return fresh test data and avoid building a general test framework.
- Let integration tests call the same request method as the application and use the existing shared settings and project inputs. Mark them with Trait("Category", "Integration"). Before any real request, complete the application's input validation and preparation. For a comparison, each integration case must check the entire comparison's inputs before making its first request, so a later missing or invalid case cannot waste earlier calls.
- Keep deterministic tests independent of remote services, credentials, and paid requests. When checking request plumbing, replace the HTTP transport or another external boundary and exercise the real serialization, agent, and validation code. Keep test doubles in tests and avoid building a second implementation of the production rules.
- Put integration tests in the counterpart file for the request or orchestration owner, such as CvExtractorTests.cs or ContextComparerTests.cs. Check the complete required pipeline there without duplicating a test file for every collaborator it calls.
- When an application exposes preparation, validation, and normalization as separate stages, let integration tests follow the same required sequence. Keep component tests focused on their stage: loaders read inputs, parsers convert representations, validators report failures, and normalizers transform accepted data. Keep complete acceptance-flow checks in the request or orchestration owner's tests.
- When moving a responsibility, update application callers, counterpart test ownership, integration sequences, comments, and README descriptions together. Move validation assertions to the validator's tests and explicitly validate inputs in pipeline tests. Do not restore obsolete side effects or remove required checks just to make old tests pass.
- Strengthen an existing test when an important assertion is missing; add a new case for a distinct behavior. For controlled comparisons, assert each prepared prompt contains the original question, not just that both prompts agree with each other.
- Keep counterpart test classes independent of execution order, shared mutable fixtures, and other tests' files or environment changes. Give each operation its own working state and each test fresh mutable data. If an existing dependency has shared mutable state, put its test callers in the same xUnit collection until that dependency is made independent; then remove the obsolete collection restriction. Do not disable parallel execution for unrelated tests.
- When fixing shared-state interference, add a focused regression check using different inputs and expected results. Coordinate concurrent workers with a barrier or another explicit signal when needed; do not rely on arbitrary sleeps or timing thresholds. Clean up temporary files and other resources even when a test fails.
- Assert observable requirements, such as nonempty results, output structure, paragraph or word limits, and evidence references required by the lesson. Avoid exact wording assertions for variable model responses unless exact wording is an explicit contract.
- For a rejection test, keep unrelated requirements valid and assert the intended exception, field, error code, or evidence flag. An unrelated error must not make the test pass. Use separate cases for distinct rules when one failed assertion would hide the others. Assert complete error wording or ordering only when that wording or ordering is part of the contract.
- For failures that must prevent paid work, assert that no request reached the injected transport while following the application's required preparation sequence. Keep live tests as provider integration checks; do not retry failed assertions, silently change models or settings, or weaken a required constraint to obtain a passing run.
- Leave qualitative judgments, such as factual meaning and useful fact selection, as manual learning exercises unless automated evaluation is requested.

## README format for every project

Every project's README.md must follow the structure and writing style of the existing project READMEs. Before writing or updating one, read the [prompt engineering](01-ai-application-fundamentals/01-prompt-engineering/prompt-engineering/README.md), [structured output](01-ai-application-fundamentals/02-structured-output/structured-output/README.md), and [context engineering](01-ai-application-fundamentals/03-context-engineering/context-engineering/README.md) examples.

For the shared class library, describe the support library and its build command using the same section order.

Keep this order, adapting the content to the project's learning concept:

1. A title in the form `# Concept: one small experiment`.
2. An opening paragraph explaining the concept and purpose in plain language, and naming the source files responsible for the main flow, request, and local checks.
3. A small concept table, followed by an explanation of the shared instruction and what changes between runs.
4. `## Execution flow`: a small top-to-bottom Mermaid flowchart showing the main steps, with a short explanation of how to read it and how important stages work.
5. `## Run`: shared configuration, `dotnet run` from the project folder, Visual Studio execution, copied inputs, exact application request counts, remote API use, model requirements, and useful failure information.
6. `## Understand the results`: explain the printed values, saved outputs, measurements, and check results that the learner needs before trying the exercises. For the shared library, explain helper return values and error messages.
7. `## Learn by changing ...`: a short numbered exercise and guidance on interpreting the results.
8. `## Files to read`: a text listing with a short purpose for each important file, including the shared helper and settings template.
9. `## Tests`: the test files, checks performed, exact command, and number of real API requests.
10. A final References line linking to relevant official documentation.

Write the execution chart in a fenced `mermaid` block using `flowchart TD`. Use plain action labels, arrows for execution order, and diamonds for important decisions or loops. Show the inputs, prompt or context preparation, model requests, local checks, and printed or saved outputs. Name the responsible source files where useful, keep request counts and call order accurate, and keep the chart aligned with the code when stages change. For the shared library, show how an application calls its helpers around the application's own request.

Keep explanations beside the section they support. Explain stage rules, such as ranking or validation, in Execution flow. Explain output values and measurements in Understand the results, before exercises that use them. Keep Run focused on setup and execution, and avoid repeating the same explanation in several sections.

When creating or modifying a README, write like a teacher explaining the experiment to a beginner:

- Explain what the concept means in plain language before discussing implementation details. Use a concrete example from the project's own sample data to make the idea easy to understand.
- Describe what information enters the program, what happens in execution order, and what the learner should inspect in the printed or saved result. Name the responsible files as part of that explanation.
- Use familiar words and short, direct sentences. Introduce technical terms only when they help the learner, and explain them when first used. Prefer a concrete action or observation over an abstract label.
- For comparisons, explain what changes and what stays fixed. Connect the result to the lesson, and make clear which checks the code performs and which judgments the learner still makes.
- When improving an existing README's language, preserve its headings, section order, concept table, exercises, commands, file list, and References line. Keep request counts, settings, paths, test descriptions, and implementation facts accurate.

Keep commands simple and describe the actual implementation and output. Link to shared/shared/AiClientFactory.cs and shared/shared/.env.example. Do not describe projects using numbered "Lab" labels.

## Check changes

- Use dotnet restore AIEngineeringTraining.slnx and dotnet build AIEngineeringTraining.slnx.
- Formatting is manual. Keep `.editorconfig` preferences as editor suggestions rather than build errors, and do not enable build-time code-style enforcement unless the user requests it.
- Deterministic checks can run with dotnet test AIEngineeringTraining.slnx --filter "Category!=Integration".
- A full dotnet test AIEngineeringTraining.slnx run makes real API calls. Read each project's README for its request count.
- Run the appropriate checks for the changed files, including existing checks affected by shared changes. Distinguish provider availability or model constraint failures from code defects.
- Review the source from a learner's perspective: the experiment stages, meaningful data types, actual request, and local checks should be easy to find and follow.
- When moving or renaming stages, update application callers, tests, README execution charts, and file lists together. Verify that the explicit flow still performs every required check and preserves the requested outputs.
- Check README links and git diff --check. Verify shared/shared/.env remains ignored.
- For an optional manual formatting check, run `dotnet format whitespace . --folder --verify-no-changes`.
- When delivering a project, name the implemented files, briefly explain the concept, give the run command, and report verification results and any remaining limitations accurately.
