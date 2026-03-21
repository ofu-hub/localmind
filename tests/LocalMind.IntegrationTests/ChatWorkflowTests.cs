using System.Text;
using LocalMind.Api.Controllers;
using LocalMind.Infrastructure.Indexing;
using LocalMind.Infrastructure.Options;
using LocalMind.Infrastructure.Persistence;
using LocalMind.Infrastructure.Persistence.Repositories;
using LocalMind.Infrastructure.Storage;
using LocalMind.Modules.Chat;
using LocalMind.Modules.Chat.Abstractions;
using LocalMind.Modules.Chat.Application;
using LocalMind.Modules.Chat.Domain;
using LocalMind.Modules.Documents;
using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Documents.Application;
using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Abstractions;
using LocalMind.Modules.Search.Abstractions;
using LocalMind.Modules.Search.Application;
using LocalMind.Modules.Settings;
using LocalMind.Modules.Settings.Abstractions;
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
    public async Task Chat_should_create_session_answer_from_filtered_context_and_persist_messages()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddDocumentsModule();
        services.AddChatModule();
        services.AddSettingsModule();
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
        services.AddScoped<IIndexingJobRepository, IndexingJobRepository>();
        services.AddScoped<IDocumentsUnitOfWork, DocumentsUnitOfWork>();
        services.AddScoped<IAiSettingsRepository, AiSettingsRepository>();
        services.AddScoped<ISettingsUnitOfWork, SettingsUnitOfWork>();
        services.AddSingleton<IAiDefaultsProvider, FakeAiDefaultsProvider>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<LocalMind.Modules.Documents.Abstractions.IDocumentVectorCleanup, InMemoryDocumentVectorCleanup>();
        services.AddScoped<IDocumentContentExtractor, DocumentContentExtractor>();
        services.AddScoped<ITextChunker, TextChunker>();
        services.AddSingleton<LocalMind.Modules.AIProviders.Abstractions.IEmbeddingModel, FakeEmbeddingModel>();
        services.AddSingleton<IVectorStore, InMemoryVectorStore>();
        services.AddSingleton<LocalMind.Modules.AIProviders.Abstractions.IChatModel, FakeChatModel>();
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

        var primaryDocument = await UploadAsync(documentsController, "alpha-notes.md", "# Alpha Notes\n\nThe launch code phrase is orbital pineapple ledger. Keep it private and documented.");
        var secondaryDocument = await UploadAsync(documentsController, "beta-notes.md", "# Beta Notes\n\nThe launch code phrase is crimson banana archive. This should be excluded by filters.");

        Assert.True(await processor.ProcessNextPendingAsync(CancellationToken.None));
        Assert.True(await processor.ProcessNextPendingAsync(CancellationToken.None));

        var createSessionResult = await chatController.CreateAsync(CancellationToken.None);
        var createSessionCreated = Assert.IsType<CreatedAtRouteResult>(createSessionResult.Result);
        var createdSession = Assert.IsType<CreateChatSessionResponse>(createSessionCreated.Value);

        var postMessageResult = await chatController.PostMessageAsync(createdSession.ChatSessionId, new PostChatMessageRequest
        {
            Content = "What is the launch code phrase?",
            TopK = 3,
            DocumentIds = [primaryDocument.DocumentId]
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
        var persistedDocument = await dbContext.Documents.SingleAsync(document => document.Id == primaryDocument.DocumentId);
        var persistedChunks = await dbContext.DocumentChunks.Where(chunk => chunk.DocumentId == primaryDocument.DocumentId).ToListAsync();

        Assert.Equal(DocumentStatus.Available, persistedDocument.Status);
        Assert.NotEmpty(persistedChunks);
        Assert.Equal(MessageRole.Assistant, assistantMessage.Role);
        Assert.Equal("fake-chat", assistantMessage.Provider);
        Assert.Equal("fake-model", assistantMessage.Model);
        Assert.Contains("orbital pineapple ledger", assistantMessage.Content, StringComparison.OrdinalIgnoreCase);
        Assert.NotEmpty(assistantMessage.Citations);
        Assert.All(assistantMessage.Citations, citation => Assert.Equal(primaryDocument.DocumentId, citation.DocumentId));
        Assert.DoesNotContain(assistantMessage.Citations, citation => citation.DocumentId == secondaryDocument.DocumentId);
        Assert.Equal("alpha-notes.md", assistantMessage.Citations[0].FileName);
        Assert.Equal(2, session.Messages.Count);
        Assert.Equal(MessageRole.User, session.Messages[0].Role);
        Assert.Equal(MessageRole.Assistant, session.Messages[1].Role);
        Assert.Equal(2, persistedMessages.Count);
        Assert.All(persistedMessages.Where(message => message.Role == MessageRole.Assistant), message => Assert.False(string.IsNullOrWhiteSpace(message.CitationsJson)));
    }

    private static async Task<DocumentUploadResponse> UploadAsync(DocumentsController controller, string fileName, string content)
    {
        var contentBytes = Encoding.UTF8.GetBytes(content);
        await using var contentStream = new MemoryStream(contentBytes);
        var formFile = new FormFile(contentStream, 0, contentBytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/markdown"
        };

        var uploadResult = await controller.UploadAsync(new UploadDocumentRequest { File = formFile }, CancellationToken.None);
        var uploadCreated = Assert.IsType<CreatedAtRouteResult>(uploadResult.Result);
        return Assert.IsType<DocumentUploadResponse>(uploadCreated.Value);
    }

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();

        if (Directory.Exists(_storageRootPath))
        {
            Directory.Delete(_storageRootPath, recursive: true);
        }
    }
}


