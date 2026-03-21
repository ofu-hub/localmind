using System.Text;
using LocalMind.Api.Controllers;
using LocalMind.Infrastructure.Indexing;
using LocalMind.Infrastructure.Options;
using LocalMind.Infrastructure.Persistence;
using LocalMind.Infrastructure.Persistence.Repositories;
using LocalMind.Infrastructure.Storage;
using LocalMind.Modules.Documents;
using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Documents.Application;
using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Abstractions;
using LocalMind.Modules.Indexing.Domain;
using LocalMind.Modules.Search.Abstractions;
using LocalMind.Modules.Search.Application;
using LocalMind.Modules.Settings.Abstractions;
using LocalMind.Modules.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalMind.IntegrationTests;

public sealed class DocumentsUploadTests : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly string _storageRootPath = Path.Combine(Path.GetTempPath(), "localmind-tests", Guid.NewGuid().ToString("N"));

    public DocumentsUploadTests()
    {
        _connection.Open();
    }

    [Fact]
    public async Task Upload_should_store_file_index_vectors_and_return_search_results()
    {
        var services = CreateServices();

        await using var serviceProvider = services.BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LocalMindDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var documentsController = scope.ServiceProvider.GetRequiredService<DocumentsController>();
        var searchController = scope.ServiceProvider.GetRequiredService<SearchController>();
        var processor = scope.ServiceProvider.GetRequiredService<DocumentIndexingProcessor>();
        var contentBytes = Encoding.UTF8.GetBytes("# LocalMind\n\nHello world from markdown indexing pipeline test. Semantic search should find this chunk.");
        await using var contentStream = new MemoryStream(contentBytes);
        var formFile = new FormFile(contentStream, 0, contentBytes.Length, "file", "notes.md")
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/markdown"
        };

        var uploadResult = await documentsController.UploadAsync(new UploadDocumentRequest { File = formFile }, CancellationToken.None);
        var createdResult = Assert.IsType<CreatedAtRouteResult>(uploadResult.Result);
        var uploadPayload = Assert.IsType<DocumentUploadResponse>(createdResult.Value);

        var processed = await processor.ProcessNextPendingAsync(CancellationToken.None);
        Assert.True(processed);

        var persistedDocument = await dbContext.Documents.SingleAsync(document => document.Id == uploadPayload.DocumentId);
        var persistedJob = await dbContext.IndexingJobs.SingleAsync(indexingJob => indexingJob.Id == uploadPayload.IndexingJobId);
        var persistedChunks = await dbContext.DocumentChunks
            .Where(documentChunk => documentChunk.DocumentId == uploadPayload.DocumentId)
            .OrderBy(documentChunk => documentChunk.ChunkIndex)
            .ToListAsync();
        var absoluteStoragePath = Path.Combine(_storageRootPath, persistedDocument.StoragePath.Replace('/', Path.DirectorySeparatorChar));

        var detailsResult = await documentsController.GetByIdAsync(uploadPayload.DocumentId, CancellationToken.None);
        var detailsOk = Assert.IsType<OkObjectResult>(detailsResult.Result);
        var details = Assert.IsType<DocumentDetailsResponse>(detailsOk.Value);

        var searchResult = await searchController.SearchAsync(new SearchRequest
        {
            Query = "semantic search markdown",
            Limit = 3,
            DocumentIds = [uploadPayload.DocumentId]
        }, CancellationToken.None);
        var searchOk = Assert.IsType<OkObjectResult>(searchResult.Result);
        var searchResponse = Assert.IsType<SearchResponse>(searchOk.Value);

        Assert.Equal("notes.md", uploadPayload.FileName);
        Assert.Equal("text/markdown", uploadPayload.ContentType);
        Assert.Equal(DocumentStatus.Uploaded, uploadPayload.Status);
        Assert.Equal(IndexingJobStatus.Pending, uploadPayload.IndexingJobStatus);
        Assert.Equal("notes.md", persistedDocument.OriginalFileName);
        Assert.Equal(DocumentStatus.Available, persistedDocument.Status);
        Assert.Equal(IndexingJobStatus.Completed, persistedJob.Status);
        Assert.Equal(IndexingJobStage.Completed, persistedJob.CurrentStage);
        Assert.NotNull(persistedJob.TotalChunkCount);
        Assert.Equal(persistedJob.TotalChunkCount, persistedJob.ProcessedChunkCount);
        Assert.NotEmpty(persistedChunks);
        Assert.All(persistedChunks, chunk => Assert.Equal(uploadPayload.DocumentId, chunk.DocumentId));
        Assert.All(persistedChunks, chunk => Assert.False(string.IsNullOrWhiteSpace(chunk.VectorId)));
        Assert.True(File.Exists(absoluteStoragePath));
        Assert.Equal(DocumentStatus.Available, details.Status);
        Assert.Equal(IndexingJobStatus.Completed, details.IndexingJobStatus);
        Assert.Equal(IndexingJobStage.Completed, details.IndexingStage);
        Assert.Equal(persistedChunks.Count, details.IndexedChunkCount);
        Assert.Equal(persistedChunks.Count, details.IndexingProcessedChunkCount);
        Assert.Equal(persistedChunks.Count, details.IndexingTotalChunkCount);
        Assert.True(details.AverageChunkLengthChars > 0);
        Assert.True(details.AverageChunkTokenCount > 0);
        Assert.True(details.MaxChunkLengthChars > 0);
        Assert.True(details.IndexingAttemptCount >= 1);
        Assert.NotEmpty(searchResponse.Results);
        Assert.Equal(uploadPayload.DocumentId, searchResponse.Results[0].DocumentId);
        Assert.Contains("semantic search", searchResponse.Results[0].Content, StringComparison.OrdinalIgnoreCase);
    }

    private ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddDocumentsModule();
        services.AddSettingsModule();
        services.AddScoped<ISearchService, SearchService>();
        services.AddSingleton(TimeProvider.System);
        services.Configure<StorageOptions>(options => options.RootPath = _storageRootPath);
        services.Configure<IndexingWorkerOptions>(options =>
        {
            options.PollingIntervalSeconds = 1;
            options.ChunkSizeCharacters = 32;
            options.ChunkOverlapCharacters = 8;
            options.TextPreviewLength = 24;
            options.EmbeddingBatchMaxInputs = 8;
            options.EmbeddingBatchMaxCharacters = 256;
        });
        services.AddDbContext<LocalMindDbContext>(options => options.UseSqlite(_connection));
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
        services.AddScoped<DocumentIndexingProcessor>();
        services.AddScoped<DocumentsController>();
        services.AddScoped<SearchController>();

        return services;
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