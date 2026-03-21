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
    public async Task Upload_should_store_file_persist_metadata_create_chunks_and_complete_indexing_job()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddDocumentsModule();
        services.AddSingleton(TimeProvider.System);
        services.Configure<StorageOptions>(options => options.RootPath = _storageRootPath);
        services.Configure<IndexingWorkerOptions>(options =>
        {
            options.PollingIntervalSeconds = 1;
            options.ChunkSizeCharacters = 32;
            options.ChunkOverlapCharacters = 8;
            options.TextPreviewLength = 24;
        });
        services.AddDbContext<LocalMindDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IDocumentChunkRepository, DocumentChunkRepository>();
        services.AddScoped<LocalMind.Modules.Indexing.Abstractions.IIndexingJobRepository, IndexingJobRepository>();
        services.AddScoped<IDocumentsUnitOfWork, DocumentsUnitOfWork>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<IDocumentContentExtractor, DocumentContentExtractor>();
        services.AddScoped<ITextChunker, TextChunker>();
        services.AddScoped<DocumentIndexingProcessor>();
        services.AddScoped<DocumentsController>();

        await using var serviceProvider = services.BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LocalMindDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var controller = scope.ServiceProvider.GetRequiredService<DocumentsController>();
        var processor = scope.ServiceProvider.GetRequiredService<DocumentIndexingProcessor>();
        var contentBytes = Encoding.UTF8.GetBytes("# LocalMind\n\nHello world from markdown indexing pipeline test.");
        await using var contentStream = new MemoryStream(contentBytes);
        var formFile = new FormFile(contentStream, 0, contentBytes.Length, "file", "notes.md")
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/markdown"
        };

        var actionResult = await controller.UploadAsync(new UploadDocumentRequest { File = formFile }, CancellationToken.None);
        var createdResult = Assert.IsType<CreatedAtRouteResult>(actionResult.Result);
        var payload = Assert.IsType<DocumentUploadResponse>(createdResult.Value);

        var processed = await processor.ProcessNextPendingAsync(CancellationToken.None);
        Assert.True(processed);

        var persistedDocument = await dbContext.Documents.SingleAsync(document => document.Id == payload.DocumentId);
        var persistedJob = await dbContext.IndexingJobs.SingleAsync(indexingJob => indexingJob.Id == payload.IndexingJobId);
        var persistedChunks = await dbContext.DocumentChunks
            .Where(documentChunk => documentChunk.DocumentId == payload.DocumentId)
            .OrderBy(documentChunk => documentChunk.ChunkIndex)
            .ToListAsync();
        var absoluteStoragePath = Path.Combine(_storageRootPath, persistedDocument.StoragePath.Replace('/', Path.DirectorySeparatorChar));

        var detailsResult = await controller.GetByIdAsync(payload.DocumentId, CancellationToken.None);
        var detailsOk = Assert.IsType<OkObjectResult>(detailsResult.Result);
        var details = Assert.IsType<DocumentDetailsResponse>(detailsOk.Value);

        Assert.Equal("notes.md", payload.FileName);
        Assert.Equal("text/markdown", payload.ContentType);
        Assert.Equal(DocumentStatus.Uploaded, payload.Status);
        Assert.Equal(IndexingJobStatus.Pending, payload.IndexingJobStatus);
        Assert.Equal("notes.md", persistedDocument.OriginalFileName);
        Assert.Equal(DocumentStatus.Available, persistedDocument.Status);
        Assert.Equal(IndexingJobStatus.Completed, persistedJob.Status);
        Assert.NotEmpty(persistedChunks);
        Assert.All(persistedChunks, chunk => Assert.Equal(payload.DocumentId, chunk.DocumentId));
        Assert.True(File.Exists(absoluteStoragePath));
        Assert.Equal(DocumentStatus.Available, details.Status);
        Assert.Equal(IndexingJobStatus.Completed, details.IndexingJobStatus);
        Assert.Equal(persistedChunks.Count, details.IndexedChunkCount);
        Assert.True(details.IndexingAttemptCount >= 1);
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