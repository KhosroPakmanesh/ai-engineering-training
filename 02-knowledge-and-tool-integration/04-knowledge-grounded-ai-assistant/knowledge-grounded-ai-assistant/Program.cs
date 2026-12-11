using System.Text.Json;
using Json.Schema;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using ResumeRag;
using ResumeRag.Stores;

namespace ResumeKnowledgeAssistant;

public static class Program
{
    private const string ProfileIdString = "alex";
    private const int ChunkSizeInt = 650;
    private const int OverlapInt = 80;
    private const int TopKInt = 3;
    private const double MinimumScoreDouble = 0.2;
    private const int ContextLimitInt = 2_400;

    // Keep console exit codes and error messages at the entry point.
    public static async Task<int> Main()
    {
        try
        {
            await RunAsync(AppContext.BaseDirectory);
            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine(
                $"The operation was canceled or exceeded its {AiClientFactory.RequestTimeoutSeconds}-second deadline.");
            return 1;
        }
        catch (Exception errorException)
        {
            Console.Error.WriteLine(errorException.Message);
            return 1;
        }
    }

    // Tests substitute the provider HTTP transport and run the same SQLite and MCP stages.
    internal static async Task<List<GroundedAnswer>> RunAsync(
        string folderString,
        ProviderSettings? embeddingProviderSettings = null,
        ProviderSettings? chatProviderSettings = null,
        HttpClient? httpClient = null,
        CancellationToken cancellationToken = default)
    {
        //------------------------------------------------------------------------//
        //                      PREPARATION AND MCP DISCOVERY                      //
        //------------------------------------------------------------------------//

        // 1. Set each question's evidence requirements in code, then check every input.
        List<AssistantQuestion> assistantQuestions =
        [
            new(
                "Which part of the library reservation API used PostgreSQL?",
                EvidenceRoute.Documents,
                "PostgreSQL"),
            new(
                "Which skills are listed in Alex’s maintained profile?",
                EvidenceRoute.Profile),
            new(
                "How did Alex use Docker on the library project, and how is it listed in the maintained profile?",
                EvidenceRoute.DocumentsAndProfile,
                "Docker"),
            new(
                "Where did Alex use Kubernetes?",
                EvidenceRoute.Documents,
                "Kubernetes")
        ];
        List<SourceDocument> sourceDocuments = await DocumentsLoader.LoadAsync(
            Path.Combine(
                folderString,
                "SampleData",
                "Documents"),
            cancellationToken);
        AssistantInputsValidator.Validate(
            sourceDocuments,
            assistantQuestions);
        List<DocumentChunk> documentChunks = MarkdownChunker.Chunk(
            sourceDocuments,
            ChunkSizeInt,
            OverlapInt);
        string schemaString = await File.ReadAllTextAsync(
            Path.Combine(
                folderString,
                "answer.schema.json"),
            cancellationToken);
        using JsonDocument answerSchemaJsonDocument = JsonDocument.Parse(
            schemaString,
            new JsonDocumentOptions
            {
                AllowDuplicateProperties = false
            });
        JsonSchema answerJsonSchema = JsonSchema.FromText(schemaString);

        // 2. Compare the stored index with the selected model before paying for embeddings.
        embeddingProviderSettings ??= await SettingsReader.ReadSettingsAsync(
            folderString,
            cancellationToken,
            useEmbeddingModelBool: true);
        chatProviderSettings ??= await SettingsReader.ReadSettingsAsync(
            folderString,
            cancellationToken);
        using var sqliteChunkStore = new SqliteChunkStore(Path.Combine(
            folderString,
            "assistant-chunks.db"));
        ChunkIndex? previousChunkIndex = await sqliteChunkStore.ReadAsync(cancellationToken);
        if (previousChunkIndex is not null)
        {
            IndexValidator.Validate(previousChunkIndex);
            IndexValidator.ValidateCompatibility(
                previousChunkIndex,
                embeddingProviderSettings.NameString,
                embeddingProviderSettings.ModelString,
                ChunkSizeInt,
                OverlapInt);
        }

        // 3. Discover capabilities once. Only the application's read tool can be advertised to the model.
        using var discoveryCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        discoveryCancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(AiClientFactory.RequestTimeoutSeconds));
        await using McpClient profileMcpClient = await ProfileTool.ConnectAsync(
            folderString,
            discoveryCancellationTokenSource.Token);
        IList<McpClientTool> mcpClientTools = await profileMcpClient.ListToolsAsync(
            cancellationToken: discoveryCancellationTokenSource.Token);
        ProfileTool.ValidateDiscovery(mcpClientTools);

        //------------------------------------------------------------------------//
        //                           DOCUMENT INDEXING                            //
        //------------------------------------------------------------------------//

        // 1. Reuse unchanged vectors and request the rest in one batch.
        List<DocumentChunk> changedDocumentChunks = IndexPreparer.FindChanged(
            documentChunks,
            previousChunkIndex);
        OutputPrinter.PrintIntroduction(
            embeddingProviderSettings,
            chatProviderSettings,
            sqliteChunkStore.DescriptionString,
            sourceDocuments,
            documentChunks.Count,
            changedDocumentChunks.Count,
            mcpClientTools);
        var aiClientFactory = new AiClientFactory();
        using IEmbeddingGenerator<string, Embedding<float>> iEmbeddingGenerator =
            aiClientFactory.CreateEmbeddingGenerator(
                embeddingProviderSettings,
                httpClient);
        var changedIndexedChunks = new List<IndexedChunk>();
        int dimensionsInt = previousChunkIndex?.IndexMetadata.DimensionsInt ?? 0;
        if (changedDocumentChunks.Count != 0)
        {
            List<string> documentTextStrings = changedDocumentChunks.Select(documentChunk =>
                documentChunk.HeadingString + "\n" + documentChunk.TextString).ToList();
            GeneratedEmbeddings<Embedding<float>> documentGeneratedEmbeddings = await ChunkEmbedder.RequestAsync(
                iEmbeddingGenerator,
                documentTextStrings,
                cancellationToken);
            EmbeddingValidator.Validate(
                documentGeneratedEmbeddings,
                changedDocumentChunks.Count,
                embeddingProviderSettings.ModelString,
                previousChunkIndex?.IndexMetadata.DimensionsInt);
            dimensionsInt = documentGeneratedEmbeddings[0].Dimensions;
            for (int indexInt = 0; indexInt < changedDocumentChunks.Count; indexInt++)
            {
                changedIndexedChunks.Add(new(
                    changedDocumentChunks[indexInt],
                    VectorMath.Normalize(documentGeneratedEmbeddings[indexInt].Vector.Span)));
            }

            OutputPrinter.PrintUsage(
                "Document embeddings",
                documentGeneratedEmbeddings.Usage);
        }

        // 2. Store the complete set of chunks and remove stale passages in one transaction.
        var indexMetadata = new IndexMetadata(
            ProviderString: embeddingProviderSettings.NameString,
            EmbeddingModelString: embeddingProviderSettings.ModelString,
            DimensionsInt: dimensionsInt,
            ChunkSizeInt: ChunkSizeInt,
            OverlapInt: OverlapInt);
        ChunkIndex desiredChunkIndex = IndexPreparer.Merge(
            indexMetadata,
            documentChunks,
            previousChunkIndex,
            changedIndexedChunks);
        IndexValidator.Validate(desiredChunkIndex);
        await sqliteChunkStore.SynchronizeAsync(
            desiredChunkIndex,
            cancellationToken);

        //------------------------------------------------------------------------//
        //                         RETRIEVAL AND CONTEXT                          //
        //------------------------------------------------------------------------//

        // 1. Embed only questions that need project notes, using the same vector space as the index.
        List<AssistantQuestion> documentAssistantQuestions = assistantQuestions
            .Where(assistantQuestion => assistantQuestion.RequiresDocumentsBool)
            .ToList();
        List<string> questionTextStrings = documentAssistantQuestions
            .Select(assistantQuestion => assistantQuestion.TextString)
            .ToList();
        GeneratedEmbeddings<Embedding<float>> questionGeneratedEmbeddings = await ChunkEmbedder.RequestAsync(
            iEmbeddingGenerator,
            questionTextStrings,
            cancellationToken);
        EmbeddingValidator.Validate(
            questionGeneratedEmbeddings,
            documentAssistantQuestions.Count,
            embeddingProviderSettings.ModelString,
            dimensionsInt);
        OutputPrinter.PrintUsage(
            "Question embeddings",
            questionGeneratedEmbeddings.Usage);

        // 2. Prepare each context before starting the first chat conversation.
        var preparedAnswersByAssistantQuestionDictionary = new Dictionary<AssistantQuestion, PreparedAnswer>();
        for (int indexInt = 0; indexInt < documentAssistantQuestions.Count; indexInt++)
        {
            AssistantQuestion assistantQuestion = documentAssistantQuestions[indexInt];
            List<float> vectorFloats = VectorMath.Normalize(questionGeneratedEmbeddings[indexInt].Vector.Span);
            List<RetrievedChunk> candidateRetrievedChunks = await sqliteChunkStore.SearchAsync(
                vectorFloats,
                TopKInt,
                cancellationToken);
            PreparedAnswer preparedAnswer = EvidenceSelector.Prepare(
                new RagQuestion(
                    assistantQuestion.TextString,
                    assistantQuestion.SkillString!),
                candidateRetrievedChunks,
                MinimumScoreDouble,
                ContextLimitInt);
            preparedAnswersByAssistantQuestionDictionary.Add(
                assistantQuestion,
                preparedAnswer);
        }

        // 3. Count eligible questions once their required passages are available.
        int answerCallsInt = assistantQuestions.Count(assistantQuestion =>
            !assistantQuestion.RequiresDocumentsBool ||
            preparedAnswersByAssistantQuestionDictionary[assistantQuestion].SelectedRetrievedChunks.Count > 0);
        int profileCallsInt = assistantQuestions.Count(assistantQuestion =>
            assistantQuestion.RequiresProfileBool &&
            (!assistantQuestion.RequiresDocumentsBool ||
                preparedAnswersByAssistantQuestionDictionary[assistantQuestion].SelectedRetrievedChunks.Count > 0));
        OutputPrinter.PrintChatPlan(
            answerCallsInt,
            profileCallsInt);

        //------------------------------------------------------------------------//
        //                        TOOL EVIDENCE AND ANSWERS                        //
        //------------------------------------------------------------------------//

        // 1. Resolve each question independently. Missing documents stop the question before a tool or chat call.
        using IChatClient answerIChatClient = aiClientFactory.CreateClient(
            chatProviderSettings,
            httpClient);
        var groundedAnswers = new List<GroundedAnswer>();
        foreach (AssistantQuestion assistantQuestion in assistantQuestions)
        {
            PreparedAnswer? preparedAnswer = preparedAnswersByAssistantQuestionDictionary
                .GetValueOrDefault(assistantQuestion);
            List<RetrievedChunk> selectedRetrievedChunks = preparedAnswer?.SelectedRetrievedChunks ?? [];
            OutputPrinter.PrintQuestion(
                groundedAnswers.Count + 1,
                assistantQuestion,
                preparedAnswer);
            var groundedAnswer = new GroundedAnswer(
                GroundedAnswer.InsufficientEvidenceString,
                [],
                []);
            if (assistantQuestion.RequiresDocumentsBool && selectedRetrievedChunks.Count == 0)
            {
                groundedAnswers.Add(groundedAnswer);
                OutputPrinter.PrintAnswer(
                    groundedAnswer,
                    "No retrieved passage met the document evidence rules.");
                continue;
            }

            // 2. For tool routes, require the actual MCP result before drafting an answer.
            ProfileCitation? profileCitation = null;
            if (assistantQuestion.RequiresProfileBool)
            {
                AgentResponse profileAgentResponse = await AssistantAgent.RequestProfileAsync(
                    assistantQuestion,
                    ProfileIdString,
                    (
                        profileIdString,
                        toolCancellationToken) => ProfileTool.CallAsync(
                        profileMcpClient,
                        profileIdString,
                        toolCancellationToken),
                    chatProviderSettings,
                    httpClient,
                    cancellationToken);
                List<string> skillStrings = AssistantAgent.CheckProfileResponse(profileAgentResponse);
                OutputPrinter.PrintToolResult(
                    ProfileIdString,
                    skillStrings.Count,
                    profileAgentResponse.Usage);
                if (assistantQuestion.SkillString is string requiredSkillString)
                {
                    skillStrings = skillStrings.Where(skillString => string.Equals(
                        skillString,
                        requiredSkillString,
                        StringComparison.OrdinalIgnoreCase)).ToList();
                }

                if (skillStrings.Count == 0)
                {
                    groundedAnswers.Add(groundedAnswer);
                    OutputPrinter.PrintAnswer(
                        groundedAnswer,
                        "The maintained profile supplied no matching skill for this question.");
                    continue;
                }

                profileCitation = new(
                    ProfileTool.GetSourceId(ProfileIdString),
                    skillStrings);
            }

            // 3. Ask for structured evidence, then check the raw JSON and its source claims in order.
            AgentResponse answerAgentResponse = await AssistantAgent.RequestAnswerAsync(
                answerIChatClient,
                assistantQuestion,
                selectedRetrievedChunks,
                profileCitation,
                answerSchemaJsonDocument.RootElement,
                cancellationToken);
            string answerString = answerAgentResponse.Messages.Single(chatMessage =>
                chatMessage.Role == ChatRole.Assistant).Text!;
            AnswerValidator.ValidateSchema(
                answerString,
                answerJsonSchema);
            groundedAnswer = JsonSerializer.Deserialize<GroundedAnswer>(answerString)
                ?? throw new InvalidDataException("The response did not contain an answer object.");
            AnswerValidator.ValidateEvidence(
                groundedAnswer,
                assistantQuestion,
                selectedRetrievedChunks,
                profileCitation);
            groundedAnswers.Add(groundedAnswer);
            OutputPrinter.PrintUsage(
                "Answer",
                answerAgentResponse.Usage);
            OutputPrinter.PrintAnswer(
                groundedAnswer,
                "The answer run found no support in the supplied evidence.");
        }

        //------------------------------------------------------------------------//
        //                                TAKEAWAY                                //
        //------------------------------------------------------------------------//

        // 1. Give the learner one input to change and explain what the citation check proves.
        OutputPrinter.PrintTakeaway();
        return groundedAnswers;
    }
}
