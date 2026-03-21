using System.Text;
using LocalMind.Api.Controllers;
using LocalMind.Infrastructure.Indexing;
using LocalMind.Infrastructure.Options;
using LocalMind.Infrastructure.Persistence;
using LocalMind.Infrastructure.Persistence.Repositories;
using LocalMind.Infrastructure.Storage;
using LocalMind.Modules.AIProviders.Abstractions;
using LocalMind.Modules.Chat;
using LocalMind.Modules.Chat.Abstractions;
using LocalMind.Modules.Chat.Application;
using LocalMind.Modules.Chat.Domain;
using LocalMind.Modules.Documents;
using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Documents.Application;
using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Abstractions;
using LocalMind.Modules.Indexing.Domain;
using LocalMind.Modules.Search.Abstractions;
using LocalMind.Modules.Search.Application;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalMind.IntegrationTests;

public sealed class ChatWorkflowTests : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly string _storageRootPath = Path.Combine(Path.GetTempPath(), "localmind-tests", Guid.NewGuid().ToString("N"));

    public ChatWorkflowTests()
    {
        _connection.Open();
    }

    [Fact]
    public async Task Chat_should_create_session_answer_from_retrieved_context_and_persist_messages()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddDocumentsModule();
        services.AddChatModule();
        services.AddScoped<ISearchService, SearchService>();
        services.AddSingleton(TimeProvider.System);
        services.Configure<StorageOptions>(options => options.RootPath = _storageRootPath);
        services.Configure<IndexingWorkerOptions>(options =>
        {
            options.PollingIntervalSeconds = 1;
            options.ChunkSizeCharacters = 48;
            options.ChunkOverlapCharacters = 8;
            options.TextPreviewLength = 40;
        });
        services.AddDbContext<LocalMindDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<IChatSessionRepository, ChatSessionRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IChatUnitOfWork, ChatUnitOfWork>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IDocumentChunkRepository, DocumentChunkRepository>();
        services.AddScoped<LocalMind.Modules.Indexing.Abstractions.IIndexingJobRepository, IndexingJobRepository>();
        services.AddScoped<IDocumentsUnitOfWork, DocumentsUnitOfWork>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<IDocumentContentExtractor, DocumentContentExtractor>();
        services.AddScoped<ITextChunker, TextChunker>();
        services.AddSingleton<IEmbeddingModel, FakeEmbeddingModel>();
        services.AddSingleton<IVectorStore, InMemoryVectorStore>();
        services.AddSingleton<IChatModel, FakeChatModel>();
        services.AddScoped<DocumentIndexingProcessor>();
        services.AddScoped<DocumentsController>();
        services.AddScoped<ChatSessionsController>();

        await using var serviceProvider = services.BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LocalMindDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var documentsController = scope.ServiceProvider.GetRequiredService<DocumentsController>();
        var chatController = scope.ServiceProvider.GetRequiredService<ChatSessionsController>();
        var processor = scope.ServiceProvider.GetRequiredService<DocumentIndexingProcessor>();
        var contentBytes = Encoding.UTF8.GetBytes("# Alpha Notes\n\nThe launch code phrase is orbital pineapple ledger. Keep it private and documented.");
        await using var contentStream = new MemoryStream(contentBytes);
        var formFile = new FormFile(contentStream, 0, contentBytes.Length, "file", "alpha-notes.md")
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/markdown"
        };

        var createSessionResult = await chatController.CreateAsync(CancellationToken.None);
        var createSessionCreated = Assert.IsType<CreatedAtRouteResult>(createSessionResult.Result);
        var createdSession = Assert.IsType<CreateChatSessionResponse>(createSessionCreated.Value);

        var uploadResult = await documentsController.UploadAsync(new UploadDocumentRequest { File = formFile }, CancellationToken.None);
        var uploadCreated = Assert.IsType<CreatedAtRouteResult>(uploadResult.Result);
        var uploadPayload = Assert.IsType<DocumentUploadResponse>(uploadCreated.Value);

        var processed = await processor.ProcessNextPendingAsync(CancellationToken.None);
        Assert.True(processed);

        var postMessageResult = await chatController.PostMessageAsync(createdSession.ChatSessionId, new PostChatMessageRequest
        {
            Content = "What is the launch code phrase?",
            TopK = 3
        }, CancellationToken.None);
        var postMessageOk = Assert.IsType<OkObjectResult>(postMessageResult.Result);
        var assistantMessage = Assert.IsType<ChatMessageResponse>(postMessageOk.Value);

        var getSessionResult = await chatController.GetByIdAsync(createdSession.ChatSessionId, CancellationToken.None);
        var getSessionOk = Assert.IsType<OkObjectResult>(getSessionResult.Result);
        var session = Assert.IsType<ChatSessionResponse>(getSessionOk.Value);

        var persistedMessages = (await dbContext.Messages
                .Where(message => message.ChatSessionId == createdSession.ChatSessionId)
                .ToListAsync())
            .OrderBy(message => message.CreatedAtUtc)
            .ToList();
        var persistedDocument = await dbContext.Documents.SingleAsync(document => document.Id == uploadPayload.DocumentId);
        var persistedChunks = await dbContext.DocumentChunks.Where(chunk => chunk.DocumentId == uploadPayload.DocumentId).ToListAsync();

        Assert.Equal(DocumentStatus.Available, persistedDocument.Status);
        Assert.NotEmpty(persistedChunks);
        Assert.Equal(MessageRole.Assistant, assistantMessage.Role);
        Assert.Equal("fake-chat", assistantMessage.Provider);
        Assert.Equal("fake-model", assistantMessage.Model);
        Assert.Contains("orbital pineapple ledger", assistantMessage.Content, StringComparison.OrdinalIgnoreCase);
        Assert.NotEmpty(assistantMessage.Citations);
        Assert.Equal(uploadPayload.DocumentId, assistantMessage.Citations[0].DocumentId);
        Assert.Equal("alpha-notes.md", assistantMessage.Citations[0].FileName);
        Assert.Equal(2, session.Messages.Count);
        Assert.Equal(MessageRole.User, session.Messages[0].Role);
        Assert.Equal(MessageRole.Assistant, session.Messages[1].Role);
        Assert.Equal(2, persistedMessages.Count);
        Assert.All(persistedMessages.Where(message => message.Role == MessageRole.Assistant), message => Assert.False(string.IsNullOrWhiteSpace(message.CitationsJson)));
    }

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();

        if (Directory.Exists(_storageRootPath))
        {
            Directory.Delete(_storageRootPath, recursive: true);
        }
    }

    private sealed class FakeEmbeddingModel : IEmbeddingModel
    {
        public Task<IReadOnlyList<float[]>> GenerateAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken)
        {
            var vectors = inputs.Select(CreateVector).ToArray();
            return Task.FromResult<IReadOnlyList<float[]>>(vectors);
        }

        private static float[] CreateVector(string input)
        {
            var vector = new float[27];
            foreach (var character in input.ToLowerInvariant())
            {
                if (character is >= 'a' and <= 'z')
                {
                    vector[character - 'a'] += 1;
                }
            }

            vector[26] = input.Length;
            return vector;
        }
    }

    private sealed class FakeChatModel : IChatModel
    {
        public Task<ChatCompletionResult> GenerateAsync(ChatCompletionRequest request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new ChatCompletionResult("The launch code phrase is orbital pineapple ledger.", "fake-chat", "fake-model"));
        }
    }

    private sealed class InMemoryVectorStore : IVectorStore
    {
        private readonly List<VectorizedDocumentChunk> _chunks = [];

        public Task UpsertAsync(IReadOnlyList<VectorizedDocumentChunk> chunks, CancellationToken cancellationToken)
        {
            foreach (var chunk in chunks)
            {
                _chunks.RemoveAll(existing => existing.ChunkId == chunk.ChunkId);
                _chunks.Add(chunk);
            }

            return Task.CompletedTask;
        }

        public Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken)
        {
            _chunks.RemoveAll(chunk => chunk.DocumentId == documentId);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<SemanticSearchMatch>> SearchAsync(float[] vector, int limit, CancellationToken cancellationToken)
        {
            var matches = _chunks
                .Select(chunk => new SemanticSearchMatch(
                    chunk.ChunkId,
                    chunk.DocumentId,
                    chunk.FileName,
                    chunk.ChunkIndex,
                    chunk.Content,
                    chunk.TextPreview,
                    CosineSimilarity(vector, chunk.Vector),
                    chunk.PageNumber,
                    chunk.SectionTitle,
                    chunk.TokenCount,
                    chunk.CharStart,
                    chunk.CharEnd))
                .OrderByDescending(match => match.Score)
                .Take(limit)
                .ToArray();

            return Task.FromResult<IReadOnlyList<SemanticSearchMatch>>(matches);
        }

        private static double CosineSimilarity(float[] left, float[] right)
        {
            double dot = 0;
            double leftNorm = 0;
            double rightNorm = 0;

            for (var index = 0; index < left.Length; index++)
            {
                dot += left[index] * right[index];
                leftNorm += left[index] * left[index];
                rightNorm += right[index] * right[index];
            }

            if (leftNorm == 0 || rightNorm == 0)
            {
                return 0;
            }

            return dot / (Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm));
        }
    }
}


