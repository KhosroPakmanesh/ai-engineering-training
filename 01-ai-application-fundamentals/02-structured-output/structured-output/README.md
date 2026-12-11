# Structured Output: one small experiment

Structured output means asking the AI to return information in a fixed format that your code can read and check. Here, the AI turns a fictional resume into a JSON profile with named fields such as `name` and `skills`. **Program.cs** follows the steps from reading the resume to presenting the result. **CvExtractor.cs** asks the model for the profile and returns Microsoft's `AgentResponse<CandidateProfile>`. **JsonResumeSchemaValidator.cs** checks the original JSON before Program.cs reads `agentResponse.Result`, which lets Agent Framework convert it into records. **ProfileValidator.cs** checks the facts against the resume, and **ProfileNormalizer.cs** cleans up supported skill names. **OutputPrinter.cs** explains the stages and prints the accepted profile.

| File or framework member | Concept |
| --- | --- |
| [profile.schema.json](profile.schema.json) | Define which fields the JSON must contain and which kinds of values they accept. |
| [Types/CandidateProfile.cs](Types/CandidateProfile.cs) | Hold the accepted profile in C# records, with null for unknown facts. |
| [CvExtractor.cs](CvExtractor.cs) | Ask the AI to fill the profile using the resume's facts. |
| [JsonResumeSchemaValidator.cs](JsonResumeSchemaValidator.cs) | Check JSON syntax and the required field names and value types. |
| `AgentResponse<CandidateProfile>.Result` | Let Agent Framework convert the checked JSON into C# records. |
| [ProfileValidator.cs](ProfileValidator.cs) | Check supporting quotes, text facts, dates, and stated durations. |
| [ProfileNormalizer.cs](ProfileNormalizer.cs) | Trim supported skill names and remove duplicates. |

The instruction in CvExtractor.cs tells the AI to use only stated facts and leave unknown values as `null`. For example, if the resume gives no phone number, the profile's phone field should be `null`. A missing collection, such as a skills list, becomes an empty array. Each request starts a fresh agent run. Program.cs validates `agentResponse.Text`, reads the typed `agentResponse.Result`, and completes the evidence checks before asking OutputPrinter.cs to print it. You can change the resume or instruction to see how they affect the profile while the required JSON format stays the same.

## Execution flow

OutputPrinter.cs first introduces the source and the separate schema and evidence checks. The model produces a proposed profile, and the program checks it before printing it. Follow the arrows to see where the AI request ends and the local checks begin. Program.cs uses preparation, request, validation and normalization, and results chapters, with numbered steps restarting in each chapter.

```mermaid
flowchart TD
    A["Program.cs<br/>Read the selected fictional resume"] --> O["OutputPrinter.cs<br/>Introduce the source and local checks"]
    O --> B["CvExtractor.cs + SettingsReader.cs<br/>Read settings and schema; create ChatClientAgent"]
    B --> C["CvExtractor.cs<br/>Call agent.RunAsync for JSON: one model call"]
    C -->|Answer| D{"CvExtractor.cs<br/>Is the answer nonempty and not cut short?"}
    D -->|Yes| R["CvExtractor.cs<br/>Wrap the original response in AgentResponse of CandidateProfile"]
    R --> E{"JsonResumeSchemaValidator.cs<br/>Does agentResponse.Text match the schema?"}
    E -->|Yes| P["Program.cs + Agent Framework<br/>Read agentResponse.Result to create profile records"]
    P --> V{"ProfileValidator.cs<br/>Do source evidence and date checks pass?"}
    V -->|Yes| F["ProfileNormalizer.cs<br/>Trim skill names and remove duplicates"]
    F --> G["OutputPrinter.cs<br/>Print the accepted profile and learning takeaway"]
    G --> H["Exit 0"]
    E -->|No| I["Program.cs<br/>Show the error and exit 1"]
    V -->|No| I
    C -->|API error| I
    D -->|No| I
    P -->|Conversion error| I
```

The schema defines field names and value types. JsonResumeSchemaValidator.cs checks the original `agentResponse.Text` against it. Only then does Program.cs read `agentResponse.Result` and ask Agent Framework to create the C# records. This order matters: converting JSON into a record can ignore an unknown field, so validating JSON serialized from that record would miss the original violation. ProfileValidator.cs then checks that the quoted text exists in the resume and contains the extracted facts. It accepts dates such as `2024`, `2024-01`, or `2024-01-31` without filling in a missing month or day. An end date that is certainly earlier than its start date is rejected.

Each public profile record lives in its own Types/ file. JsonPropertyName attributes preserve the original JSON fields while C# members include their complete types. Only a profile that passes these checks reaches skill cleanup and presentation. ProfileNormalizer.cs trims skill names and keeps the first version of each name, ignoring case. OutputPrinter.cs serializes the accepted records for display using the existing indented JSON format. A failed check stops the flow; missing input files or settings stop it before the request.

CvExtractor.cs creates a ChatClientAgent with its instructions and generation settings in ChatOptions. It supplies the schema through ChatResponseFormat.ForJsonSchema and requests strict output, then calls RunAsync directly. [AiClientFactory.cs](../../../shared/shared/AiClientFactory.cs) supplies the IChatClient and adds provider.require_parameters=true only for OpenRouter. CvExtractor.cs contains no provider branch or provider SDK options. CvExtractor.cs checks the native finish reason and final assistant text before both providers' responses follow the same local schema and evidence checks.

The extractor returns `new AgentResponse<CandidateProfile>(agentResponse, jsonSerializerOptions)`. This native framework type retains the original JSON and converts it only when `Result` is read; wrapping it makes no additional model request. The pinned Agent Framework version's `RunAsync<CandidateProfile>` helper generates a schema from the C# types, replacing the authored request schema. That generated schema omits rules such as nonempty quotes and nonnegative durations. Keeping `RunAsync` with the authored schema, followed by Microsoft's typed response, preserves both the request contract and the separate local validation stages.

The [shared retry policy](../../../shared/shared/Providers/AiRetryPolicy.cs) can resend a temporary HTTP failure twice inside the agent call. It keeps the same schema, instructions, and resume. Local schema or evidence failures are not retried.

## Run

Install the .NET 10 SDK. All projects use one settings file: `shared/shared/.env` in the repository root. If it is missing, copy [shared/shared/.env.example](../../../shared/shared/.env.example) to that path. Choose an AI provider with `AI_PROVIDER`, then configure its API key and model using the [shared setup instructions](../../../shared/shared/README.md#run). Only the selected provider's values are required. Rebuild after changing the settings.

Then run from this folder:

```sh
dotnet run
```

You can also run the project in Visual Studio. Set `structured-output` as the startup project. A build copies the resumes, JSON schema, and shared settings into the folder containing the executable. The program reads those copies. Edit the original project files and rebuild to try your changes. The first build downloads the packages if needed.

[SettingsReader.cs](../../../shared/shared/SettingsReader.cs) reads the copied settings file, and [AiClientFactory.cs](../../../shared/shared/AiClientFactory.cs) provides the client used by the lesson's agent; Git ignores your `.env` file. Changing the selected provider or model requires no lesson code changes. CvExtractor.cs prints the selected model and provider. Each run makes **one model call**, normally one real HTTP request and at most **three HTTP attempts** with retries. They send the fictional resume to the selected AI provider and may charge your account. The call allows up to 4,096 output tokens, the small pieces of text counted by the model. Temperature controls variation in the generated text and is set to 0.1. The call has a 120-second total deadline, including retry waits and attempts.

Choose a model and provider that support JSON Schema structured output, temperature, and the output token limit. A schema describes the fields and value types the answer must contain. Gemini supports a subset of JSON Schema, so the selected model must accept this lesson's schema. If the request fails, the program prints the HTTP status and provider error message. HTTP 429 means the provider is limiting requests, has no remaining quota, or is too busy. Wait and try again, or check the quota and model in `shared/shared/.env`. After changing that file, stop any running debugging session and rebuild to copy the new settings.

## Understand the results

An empty answer or one cut short by the output limit is rejected. If the JSON or extracted values fail a check, the program reports where it failed and exits with code 1. OutputPrinter.cs prints a profile only after its schema, evidence, and normalization stages finish. The application displays the indented JSON in the console; it does not save a profile file.

Green headings separate the introduction, accepted profile, and takeaway. A white divider identifies Profile 1. Provider details appear in grey. The shared ConsoleOutput.cs helper restores the original console colour, and redirected output stays plain text. The final takeaway suggests trying the ambiguous resume and checking its unknown fields.

A message such as `HTTP 503. Retry 1/2 in 2.3 seconds.` means the shared policy will send the same request again. No retry message appears when the first attempt succeeds. See the [shared retry explanation](../../../shared/shared/README.md#understand-the-results) for delays and failures after the attempt limit.

The profile uses `null` for unknown facts and arrays for `experience`, `education`, and `skills`. Each item's `evidence` gives a source filename and a supporting quote. Compare those quotes with the resume to understand where the values came from.

You still need to judge meaning: a quote mentioning a qualification does not prove the candidate earned it. The model can also give a different response when you repeat the same request.

## Learn by changing a prompt

1. Read [the resume](SampleData/resume.md). Predict which facts will become text, which will become lists, and which fields should be `null`.
2. Run the program and compare its profile with the resume and [the expected example](SampleData/profile.example.json). Look for a source quote supporting each extracted item.
3. Change `resumeFileNameString` at the top of Program.cs to `resume-ambiguous.md` and run again. The missing degree, phone, and skill proficiency should remain `null`. The ambiguous start date should also be `null`, and SQL should appear once.
4. Change one instruction in CvExtractor.cs and run again. Each run makes another model call, with up to three HTTP attempts. Observe which values change and which fields the schema still requires.

## Files to read

```text
Program.cs                                    Main extraction flow and selected resume
OutputPrinter.cs                              Stage explanations, accepted JSON display, and takeaway
CvExtractor.cs                                Extraction instruction, authored schema, native request, and typed response
Types/CandidateProfile.cs                     Accepted contact facts and resume entries
Types/Evidence.cs                             Source filename and exact supporting quote
Types/Experience.cs                           Stated job facts, dates, and duration
Types/Education.cs                            Nullable education facts and supporting quote
Types/Skill.cs                                Stated skill and optional proficiency
JsonResumeSchemaValidator.cs                  JSON syntax and schema checks
ProfileValidator.cs                           Source facts, evidence, dates, and durations
ProfileNormalizer.cs                          Skill-name trimming and duplicate removal
profile.schema.json                           Required JSON structure
../../../shared/shared/SettingsReader.cs         Shared provider selection and settings parsing
../../../shared/shared/AiClientFactory.cs        Provider client construction and compatibility
../../../shared/shared/ConsoleOutput.cs          Shared headings and terminal colour handling
../../../shared/shared/Providers/AiRetryPolicy.cs  Internal bounded HTTP retry policy
../../../shared/shared/ProviderSettings.cs       Selected provider connection values
../../../shared/shared.tests/AiClientFactoryTests.cs  Native requests and provider compatibility
../../../shared/shared/.env                      Provider selection, keys, and models
../../../shared/shared/.env.example              Template for creating the shared settings
SampleData/resume.md                         Complete fictional resume
SampleData/resume-ambiguous.md               Missing facts and an ambiguous date
SampleData/profile.example.json              Expected example profile
structured-output.csproj                      .NET 10 project, JSON validation dependency, and shared reference
```

Follow Program.cs from reading the resume to requesting, checking, and presenting the profile. The printed JSON lets you inspect both the extracted facts and the quotes used to support them.

## Tests

The solution includes `structured-output.tests`, a small xUnit project with eighteen cases: sixteen deterministic cases and two integration cases. Test files match the source files they check.

| Test file | Checks |
| --- | --- |
| [CvExtractorTests.cs](../structured-output.tests/CvExtractorTests.cs) | A local response fixture and a native request over injected HTTP pass schema validation, conversion, evidence checks, and normalization. Empty/truncated answers and cancellation are checked locally. Two integration cases call the public extractor and check real responses and unknown facts. |
| [JsonResumeSchemaValidatorTests.cs](../structured-output.tests/JsonResumeSchemaValidatorTests.cs) | Malformed JSON, duplicate field names, multiple top-level objects, unknown fields, and schema violations are rejected. |
| [ProfileValidatorTests.cs](../structured-output.tests/ProfileValidatorTests.cs) | Source facts and exact quotes, explicitly stated durations, partial dates, chronology, a valid call after a rejected profile, and independent concurrent validations. |
| [ProfileNormalizerTests.cs](../structured-output.tests/ProfileNormalizerTests.cs) | Skill names are trimmed and the first duplicate is preserved with its evidence. |

The integration tests call the public `CvExtractor.ExtractAsync(rawStringResume, resumeFileNameString)` method, just like the console app, and use the same settings and resumes copied into the test output folder through the project reference. Both the application and integration tests validate the original JSON before reading `agentResponse.Result`, then check evidence and normalize the profile. Deterministic tests use fixtures and an injected HTTP transport. They exercise the real extractor, authored schema request, complete acceptance sequence, empty/truncated responses, and cancellation without credentials or real API requests. Serializing the normalized profile is checked against the authored schema to preserve its original JSON field names. [ProfileTestData.cs](../structured-output.tests/TestData/ProfileTestData.cs) reads fixtures directly with System.Text.Json and supplies fresh records for component tests. ProfileValidator creates a fresh instance for each call. That instance holds the source text, filename, and errors, so test classes can run independently. A concurrency regression test starts checks for different fictional sources together and verifies that each accepted or rejected profile keeps its own result. Common provider configuration and client behavior are tested separately in [shared.tests](../../../shared/shared.tests/shared.tests.csproj).

From the repository root, run:

```sh
dotnet test 01-ai-application-fundamentals/02-structured-output/structured-output.tests/structured-output.tests.csproj
```

You can also use Visual Studio's Test Explorer. A complete test run makes **two model calls**, normally two real HTTP requests and up to **six HTTP attempts** with retries. The integration tests check that the profile has a name and entries for experience, education, and skills, and keeps missing facts as `null`. The profiles appear in test output. Missing settings, API errors, and rejected model output fail the tests. A busy provider can cause a failure even when the code is working. Read the profile and its supporting quotes yourself to judge whether the facts mean what the AI claims.

References: [Microsoft Agent Framework structured output](https://learn.microsoft.com/en-us/agent-framework/agents/structured-outputs), [official OpenAI .NET SDK](https://github.com/openai/openai-dotnet), [OpenRouter structured output](https://openrouter.ai/docs/guides/features/structured-outputs), and [Gemini structured output](https://ai.google.dev/gemini-api/docs/structured-output).
