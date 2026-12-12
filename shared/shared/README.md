# Shared Plumbing: one small library

This library supplies the model connections for the lessons. **AiClientFactory.cs** registers lightweight provider strategies and selects one to create an `IChatClient` or an `IEmbeddingGenerator<string, Embedding<float>>`. Each strategy under **Providers/** owns its name, configuration keys, endpoint, and provider-specific options. **SettingsReader.cs** parses the settings into a **ProviderConfiguration** that supplies **ProviderSettings** for each requested model. The lessons make their agent, embedding, and evaluation calls directly using Microsoft Agent Framework and Microsoft.Extensions.AI types. **ConsoleOutput.cs** supplies simple headings and coloured lines. Each application's **OutputPrinter.cs** owns its teaching text and result formatting.

| Method or value | Purpose |
| --- | --- |
| new AiClientFactory() | Register the internal provider strategies. |
| aiClientFactory.CreateClient | Let the selected strategy create a disposable IChatClient. |
| aiClientFactory.CreateEmbeddingGenerator | Let the selected strategy create a disposable Microsoft IEmbeddingGenerator. |
| SettingsReader.ReadConfigurationAsync and ParseSettings | Read the file, parse its values, and select the provider once. |
| ProviderConfiguration | Check the key and requested model roles using that settings snapshot. |
| SettingsReader.ReadSettingsAsync | Read the chat model or pass `useEmbeddingModelBool: true` to read the embedding model. |
| SettingsReader.ReadComparisonSettingsAsync | Resolve the baseline and candidate models from one settings snapshot for LLM Benchmarking. |
| ProviderSettings | Hold the selected provider's connection values without printing credentials. |
| AiClientFactory.RequestTimeoutSeconds | Supply the common 120-second value for the SDK and each lesson's native deadline. |
| AiClientFactory.MaxRetries | Expose the two-retry limit without exposing the internal HTTP policy. |
| ConsoleOutput.PrintHeading and PrintColoredLine | Print consistent headings and optional colours without owning lesson behavior. |

The factory is the shared entry point for creating model clients. Its constructor registers each strategy under its own name. Only the selected strategy creates an SDK client for a requested role. To add a provider, implement an internal strategy and register it in the factory constructor. The strategies reuse the same internal OpenAI-compatible transport and expose the common chat and embedding interfaces to the lessons.

## Execution flow

Follow the arrows from settings to the selected provider, then through the lesson's own framework call. The factory selects the client. The lesson owns its requests and local checks.

```mermaid
flowchart TD
    A["SettingsReader.cs<br/>Read the copied .env file"] --> B["AiClientFactory constructor<br/>Register lightweight provider strategies"]
    B --> C{"ProviderConfiguration.cs<br/>Resolve the provider for each requested role.<br/>Are its key and model usable?"}
    C -->|Yes| K{"Learning application<br/>Chat or embeddings?"}
    K -->|Chat| D["Learning application<br/>Create a factory and call CreateClient"]
    K -->|Embeddings| BE["Embedding provider strategy<br/>Call CreateEmbeddingGenerator for Microsoft IEmbeddingGenerator"]
    BE --> BR["Learning application<br/>Link a native deadline and call generator.GenerateAsync"]
    BR --> H
    D --> E["Selected provider strategy<br/>Create its IChatClient with internal HTTP policy"]
    E --> I{"Agent or model judge?"}
    I -->|Agent| F["Learning application<br/>Create ChatClientAgent and ChatOptions and link one native deadline"]
    I -->|Judge| J["Learning application<br/>Set a native deadline and call EvaluateAsync with ChatConfiguration"]
    J --> H
    F --> G["Learning application<br/>Call agent.RunAsync"]
    G --> H["Provider client<br/>Send the HTTP request"]
    H -->|Temporary HTTP error| R{"Internal retry policy<br/>Retries and deadline remaining?"}
    R -->|Yes| W["Honor Retry-After, add jitter, and resend"]
    W --> H
    R -->|No| X["Learning application<br/>Report the failure using the lesson's result and exit rules"]
    H -->|Embedding response| BO["Shared SDK policies<br/>Handle provider defaults; check and order raw indexes"]
    BO --> BA["Microsoft adapter<br/>Return GeneratedEmbeddings of Embedding values"]
    BA --> BV["Learning application<br/>Validate count, models, vectors, and compatibility"]
    BO -->|Failure| X
    BV --> P
    BV -->|Failure| X
    H -->|Judge response| JV["Native evaluator and lesson<br/>Read and check the rating"]
    JV --> P
    H -->|Chat reply for agent| T{"Native function loop<br/>Tool requested?"}
    T -->|Yes| U["Lesson + framework<br/>Run the registered C# function and retain its result"]
    U --> H
    U -->|Failure| X
    T -->|No| V["Learning application<br/>Check finish reason, final text, and lesson evidence"]
    V --> P["Lesson OutputPrinter.cs + shared ConsoleOutput.cs<br/>Present results after local checks"]
    C -->|No| X
    V -->|Failure| X
```

SettingsReader uses the registered strategies to select the chat and embedding providers. ProviderConfiguration checks the models the lesson requests before any remote work. This lets Hybrid LLM Evaluation resolve the judge from one snapshot and check the baseline and candidate from that same snapshot when the learner selects the benchmark.

The strategies use Providers/OpenAiCompatibleClient.cs to construct native OpenAI .NET SDK chat or embedding clients with the selected model, credentials, endpoint, HTTP transport, and retry policy. Provider response conventions are handled before EmbeddingResponseOrderPolicy rejects ambiguous omissions, duplicates, and invalid indexes and restores input order. Microsoft's standard AsIEmbeddingGenerator adapter converts the ordered SDK response into `GeneratedEmbeddings<Embedding<float>>` without exposing SDK types in the lesson. For chat schema or tool requests, the internal chat adapter clones native options and creates fresh underlying options for each model turn. It preserves any opaque assistant tool metadata for the next turn.

Lessons use a native linked CancellationTokenSource around a complete agent operation, embedding batch, or model evaluator request. They call CancelAfter with AiClientFactory.RequestTimeoutSeconds. The 120-second deadline covers the operation's model turns, local tools, HTTP attempts, and retry waits. The SDK also uses 120 seconds for its network timeout. The lesson keeps the checks for answers, vectors, or ratings beside the stages that use them.

The internal Providers/AiRetryPolicy.cs permits two retries for HTTP 408, 429, 500, 502, 503, and 504. It waits about 2 seconds before the first retry and 4 seconds before the second, plus 0-0.5 seconds of random variation called jitter. A longer Retry-After value takes priority. Cancellation stops requests and waits. Authentication, configuration, local validation, and network exceptions without an HTTP response are not retried. Retries neither restart the agent nor switch providers.

## Run

Install the .NET 10 SDK. Copy [.env.example](.env.example) to `shared/shared/.env`, paste one settings block below, and replace the example API keys for the roles your lesson uses. Git ignores this settings file. When `AI_PROVIDER` is absent, existing settings files use OpenRouter. A blank or unsupported selector produces an error.

| Model role | When the lesson uses it |
| --- | --- |
| Primary chat | Generates answers. In benchmark lessons it is also the baseline. |
| Embedding | Converts text into vectors for Semantic Search, RAG, and Knowledge-Grounded AI Assistant. RAG and the assistant also use chat. |
| Comparison | Generates candidate answers in LLM Benchmarking and Hybrid LLM Evaluation. It must differ from the baseline. |
| Judge | Rates answers in Hybrid LLM Evaluation. Choose a model other than the two it judges and run calibration before the live comparison. |

Use the lesson README to check its requirements for temperature, output limits, function tools, or the supplied JSON Schema. The blocks below give starting models for each role. Model availability and supported settings depend on the endpoint. Judge suitability depends on the calibration results.

### OpenRouter

Get an API key from the [OpenRouter dashboard](https://openrouter.ai/settings/keys).

```dotenv
AI_PROVIDER=openrouter
OPENROUTER_API_KEY=your-key
OPENROUTER_MODEL=nvidia/nemotron-3-ultra-550b-a55b:free
OPENROUTER_EMBEDDING_MODEL=openai/text-embedding-3-small
OPENROUTER_COMPARISON_MODEL=openai/gpt-oss-20b
OPENROUTER_JUDGE_MODEL=openai/gpt-4o
```

The free Nemotron endpoint supports function tools. For lessons that require JSON Schema, including Hybrid LLM Evaluation's live generation, set `OPENROUTER_MODEL=qwen/qwen3.8-27b`. The strategy uses `provider.require_parameters=true` to route schema and tool requests to endpoints that support those parameters. Upstream deployments can differ, so benchmark results describe the models as served. [OpenRouterProvider.cs](Providers/OpenRouterProvider.cs) · [Nemotron model details](https://openrouter.ai/nvidia/nemotron-3-ultra-550b-a55b:free) · [Qwen model details](https://openrouter.ai/qwen/qwen3.8-27b) · [Endpoint support for structured output](https://openrouter.ai/docs/guides/features/structured-outputs#model-support)

The comparison example uses the same GPT-OSS 20B model ID as the Groq block. Microsoft lists GPT-4o as a model it tested with both evaluator prompts. It still has to meet the lesson's calibration thresholds. [Comparison model](https://openrouter.ai/openai/gpt-oss-20b) · [Judge model](https://openrouter.ai/openai/gpt-4o) · [Microsoft groundedness rubric](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.evaluation.quality.groundednessevaluator) · [Microsoft relevance rubric](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.evaluation.quality.relevanceevaluator)

The embedding example uses Text Embedding 3 Small. Check the model catalog for other IDs and the provider listings for the requested parameters. [Embedding model](https://openrouter.ai/openai/text-embedding-3-small) · [OpenRouter model catalog](https://openrouter.ai/models) · [Rate limits](https://openrouter.ai/docs/api-reference/limits)

### Gemini

Get an API key from [Google AI Studio](https://aistudio.google.com/apikey).

```dotenv
AI_PROVIDER=gemini
GEMINI_API_KEY=your-key
GEMINI_MODEL=gemini-3.5-flash-lite
GEMINI_EMBEDDING_MODEL=gemini-embedding-001
GEMINI_COMPARISON_MODEL=gemini-3.1-flash-lite
GEMINI_JUDGE_MODEL=gemini-3.8-flash
```

The lessons use the OpenAI-compatible endpoint. Check whether it accepts the lesson's temperature and the keywords in its JSON Schema. [Model catalog](https://ai.google.dev/gemini-api/docs/models) · [OpenAI compatibility](https://ai.google.dev/gemini-api/docs/openai) · [JSON Schema support](https://ai.google.dev/gemini-api/docs/structured-output) · [Parameter guidance](https://ai.google.dev/gemini-api/docs/troubleshooting#recitation-issue)

The strategy omits explicit zero frequency and presence penalties. It restores an omitted embedding index zero only when one index is absent and all positive indexes appear once. The shared chat adapter retains Gemini thought signatures for the next tool turn, including those received through OpenRouter. [GeminiProvider.cs](Providers/GeminiProvider.cs)

### Groq

Get a chat API key from [Groq Console](https://console.groq.com/keys). For lessons that use embeddings, get a second key from [Google AI Studio](https://aistudio.google.com/apikey).

```dotenv
AI_PROVIDER=groq
GROQ_API_KEY=your-key
GROQ_BASE_URL=https://api.groq.com/openai/v1
GROQ_MODEL=qwen/qwen3.8-27b
GROQ_COMPARISON_MODEL=openai/gpt-oss-20b
GROQ_JUDGE_MODEL=openai/gpt-oss-120b
GEMINI_API_KEY=your-key
GEMINI_EMBEDDING_MODEL=gemini-embedding-001
```

Chat goes to Groq and embeddings go to Gemini. The Groq chat model supports tools and JSON Schema in separate requests, as used in the cumulative lessons. The strategy omits explicit zero frequency and presence penalties. The base URL shown is the default. A custom base URL must use HTTPS and omit credentials, query, and fragment. The client adds the chat completions path. [GroqProvider.cs](Providers/GroqProvider.cs) · [Groq model details](https://console.groq.com/docs/model/qwen/qwen3.8-27b) · [Structured output support](https://console.groq.com/docs/structured-outputs) · [OpenAI compatibility](https://console.groq.com/docs/openai)

### Hybrid LLM Evaluation pacing

The first attempt for each model can start immediately. Later attempts, including retries, follow the minimum gaps below. Pacing waits count toward the request deadline and reported latency. The first and last of 16 calibration calls are at least 3 minutes 15 seconds apart with a 13-second gap and at least 4 minutes apart with a 16-second gap.

| Provider | Model IDs | Minimum gap between HTTP attempts |
| --- | --- | --- |
| Gemini | `gemini-3.5-flash-lite` | 5 seconds |
| Gemini | `gemini-3.1-flash-lite`, `gemini-3.8-flash` | 13 seconds |
| Groq | `openai/gpt-oss-120b` | 16 seconds |

Pacing helps with per-minute limits within one run. Other runs can use the same quota. On a tier with 20 daily judge requests, calibration uses 16 and leaves four for live judging, which can use up to 16 more. [Gemini rate limits](https://ai.google.dev/gemini-api/docs/rate-limits) · [Groq rate limits](https://console.groq.com/docs/rate-limits)

### Build

From this folder, build the library:

```sh
dotnet build
```

shared.csproj copies .env into build output, and application/test project references carry that same file into their outputs. Rebuild after editing the original settings. This is a class library; use dotnet run from a learning application's folder or select that application as the Visual Studio startup project.

Applications and tests use OpenAI, Microsoft.Agents.AI, Microsoft.Extensions.AI.OpenAI, and System.ClientModel through the shared project reference. The shared project file pins their versions. [Shared AI packages](shared.csproj)

Building and running shared tests makes zero real model requests. Lessons send fictional inputs to the services configured for the roles they use and may charge your account. A model call normally sends one HTTP request and permits up to three attempts. Each lesson's README gives its exact call count.

## Understand the results

ProviderConfiguration returns ProviderSettings after checking the selected key and requested model for missing values and example placeholders. ProviderSettings.ToString shows only the provider name and model. The actual request checks whether the credentials work and the model is available.

CreateClient returns a disposable native IChatClient. CreateEmbeddingGenerator returns a disposable `Microsoft.Extensions.AI.IEmbeddingGenerator<string, Embedding<float>>`. Its GenerateAsync returns `GeneratedEmbeddings<Embedding<float>>` in input order, with returned model names and any reported usage. Raw index checks and ordering stay below Microsoft's adapter. The lesson checks count, model names, and vector values before a separate normalization stage. AgentResponse, UsageDetails, and FunctionResultContent remain framework types used by the lessons. Missing token counts stay unknown. ContextComparer maps them into its existing report format. ExperienceAssistant configures its native function loop and iteration limit, and its callback enforces one execution before calculation. After native response checks, Program.cs validates execution, asks ExperienceResponseParser to read the final answer and result, and validates that answer. Earlier assistant preambles are excluded.

Each chat request method rejects empty final assistant text and ChatFinishReason.Length. Embedding validation in the lesson checks model names, response count, vector sizes, numerical finiteness, and nonzero length. Shared SDK policies check the raw index mapping before Microsoft's adapter drops those indexes. The application prints native SDK exception messages for API failures and simple messages for local failures. Cancellation remains OperationCanceledException. There is no shared request, response, deadline, response-check, or error-presentation facade.

A retry prints a message such as HTTP 503. Retry 1/2 in 2.3 seconds. A successful first attempt prints no retry message. After two retries fail, the final SDK exception reaches the application. A long Retry-After wait can exhaust the complete run's deadline before another attempt.

ConsoleOutput.PrintHeading prints a green title and divider. PrintColoredLine applies the requested colour only for an interactive terminal and restores the original colour in `finally`. Both return no value. Redirected output stays plain text, so lesson printers keep text labels that explain every result without colour. This static helper reads no settings, makes no requests, and performs no lesson checks. Application entry points still print native exception messages to Console.Error.

## Learn by changing a check

1. Read ParseSettings in SettingsReader.cs. Predict what it does with a comment line, a quoted model name, and an equals sign inside a value.
2. Compare your prediction with [SettingsReaderTests.cs](../shared.tests/SettingsReaderTests.cs). These tests use made-up settings, so you can explore the parsing rules without a real API key.
3. Change one test input and run the shared tests. Observe why the settings or response are accepted or rejected.

## Files to read

```text
AiClientFactory.cs                               Manual strategy registration and selected-client creation
SettingsReader.cs                                Read and parse one provider settings snapshot
ProviderConfiguration.cs                         Resolve and check requested models
ProviderSettings.cs                              Connection record with a credential-safe ToString
ConsoleOutput.cs                                 Shared heading style and terminal colour handling
Providers/IAiProviderStrategy.cs                  Internal strategy contract for Microsoft chat and embedding interfaces
Providers/                                       Provider configuration, endpoints, and compatibility behavior
Providers/OpenAiCompatibleClient.cs              Common SDK setup, native options, and tool metadata
Providers/EmbeddingResponseOrderPolicy.cs        Raw embedding index checks and input ordering
Providers/AiRetryPolicy.cs                       Internal bounded HTTP retries and provider waits
shared.csproj                                    Provider SDK dependencies and copied settings
../shared.tests/AiClientFactoryTests.cs           Native requests, strategies, metadata, and cancellation
../shared.tests/SettingsReaderTests.cs            Configuration selection and parsing
../shared.tests/ProviderConfigurationTests.cs     Model roles and credential validation
../shared.tests/ProviderSettingsTests.cs          Credential-safe descriptions
../shared.tests/Providers/EmbeddingResponseOrderPolicyTests.cs  Mapping checks through Microsoft's adapter
../shared.tests/Providers/AiRetryPolicyTests.cs   Retry behavior through the SDK pipeline
.env                                             Provider selection, keys, and models
.env.example                                     Settings template
```

## Tests

Shared tests exercise registered provider strategies through the real SDK and framework with a local HTTP transport. They require no credentials and make zero real API requests.

| Test file | Checks |
| --- | --- |
| [AiClientFactoryTests.cs](../shared.tests/AiClientFactoryTests.cs) | Provider selection, endpoint and credential routing for each role, schemas and tools, tool metadata, usage, native errors, cancellation, and provider response conventions. |
| [SettingsReaderTests.cs](../shared.tests/SettingsReaderTests.cs) | Parsing comments, quotes and equals signs, plus provider selection and invalid selectors. |
| [ProviderConfigurationTests.cs](../shared.tests/ProviderConfigurationTests.cs) | Selected credentials, missing values, placeholders, mixed-provider settings, base URL validation, and distinct baseline and candidate models. |
| [ProviderSettingsTests.cs](../shared.tests/ProviderSettingsTests.cs) | Descriptions omit credentials. |
| [Providers/EmbeddingResponseOrderPolicyTests.cs](../shared.tests/Providers/EmbeddingResponseOrderPolicyTests.cs) | Input ordering, metadata preservation, and rejection of duplicate, missing, negative, and out-of-range embedding indexes. |
| [Providers/AiRetryPolicyTests.cs](../shared.tests/Providers/AiRetryPolicyTests.cs) | Request preservation, retry limits, permanent errors, Retry-After, cancellation, and synchronous SDK calls. |

The HTTP handlers and recording retry policy have separate files beside their tests: [AiClientFactoryTests.ResponseHandler.cs](../shared.tests/AiClientFactoryTests.ResponseHandler.cs), [Providers/AiRetryPolicyTests.ResponseHandler.cs](../shared.tests/Providers/AiRetryPolicyTests.ResponseHandler.cs), [Providers/AiRetryPolicyTests.RecordingRetryPolicy.cs](../shared.tests/Providers/AiRetryPolicyTests.RecordingRetryPolicy.cs), and [Providers/EmbeddingResponseOrderPolicyTests.ResponseHandler.cs](../shared.tests/Providers/EmbeddingResponseOrderPolicyTests.ResponseHandler.cs). Partial containing test classes preserve each nested helper's existing name and visibility.

From the repository root, run:

```sh
dotnet test shared/shared.tests/shared.tests.csproj
```

You can also use Visual Studio's Test Explorer. Retry tests record requested waits without sleeping. The learning applications retain their own native response checks. Function-calling tests check the native iteration limit, final answer, and calculator evidence.

References: [Microsoft.Extensions.AI embeddings](https://learn.microsoft.com/en-us/dotnet/ai/iembeddinggenerator), [MSBuild project items and references](https://learn.microsoft.com/en-us/visualstudio/msbuild/common-msbuild-project-items), [official OpenAI .NET SDK](https://github.com/openai/openai-dotnet), [Agent Framework function tools](https://learn.microsoft.com/en-us/agent-framework/agents/tools/function-tools), and [ClientRetryPolicy](https://learn.microsoft.com/en-us/dotnet/api/system.clientmodel.primitives.clientretrypolicy).
