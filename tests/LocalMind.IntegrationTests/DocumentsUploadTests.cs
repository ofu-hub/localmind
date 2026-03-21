using System.Text;
using LocalMind.Api.Controllers;
using LocalMind.Infrastructure.Options;
using LocalMind.Infrastructure.Persistence;
using LocalMind.Infrastructure.Persistence.Repositories;
using LocalMind.Infrastructure.Storage;
using LocalMind.Modules.Documents;
using LocalMind.Modules.Documents.Abstractions;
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
    public async Task Upload_should_store_file_persist_metadata_and_create_pending_indexing_job()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddDocumentsModule();
        services.AddSingleton(TimeProvider.System);
        services.Configure<StorageOptions>(options => options.RootPath = _storageRootPath);
        services.AddDbContext<LocalMindDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<LocalMind.Modules.Indexing.Abstractions.IIndexingJobRepository, IndexingJobRepository>();
        services.AddScoped<IDocumentsUnitOfWork, DocumentsUnitOfWork>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<DocumentsController>();

        await using var serviceProvider = services.BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LocalMindDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var controller = scope.ServiceProvider.GetRequiredService<DocumentsController>();
        var contentBytes = Encoding.UTF8.GetBytes("# LocalMind\n\nHello world");
        await using var contentStream = new MemoryStream(contentBytes);
        var formFile = new FormFile(contentStream, 0, contentBytes.Length, "file", "notes.md")
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/markdown"
        };

        var actionResult = await controller.UploadAsync(new UploadDocumentRequest { File = formFile }, CancellationToken.None);
        var createdResult = Assert.IsType<CreatedAtActionResult>(actionResult.Result);
        var payload = Assert.IsType<LocalMind.Modules.Documents.Application.DocumentUploadResponse>(createdResult.Value);

        var persistedDocument = await dbContext.Documents.SingleAsync(document => document.Id == payload.DocumentId);
        var persistedJob = await dbContext.IndexingJobs.SingleAsync(indexingJob => indexingJob.Id == payload.IndexingJobId);
        var absoluteStoragePath = Path.Combine(_storageRootPath, persistedDocument.StoragePath.Replace('/', Path.DirectorySeparatorChar));

        Assert.Equal("notes.md", payload.FileName);
        Assert.Equal("text/markdown", payload.ContentType);
        Assert.Equal(LocalMind.Modules.Documents.Domain.DocumentStatus.Uploaded, payload.Status);
        Assert.Equal(LocalMind.Modules.Indexing.Domain.IndexingJobStatus.Pending, payload.IndexingJobStatus);
        Assert.Equal("notes.md", persistedDocument.OriginalFileName);
        Assert.Equal(LocalMind.Modules.Documents.Domain.DocumentStatus.Uploaded, persistedDocument.Status);
        Assert.Equal(LocalMind.Modules.Indexing.Domain.IndexingJobStatus.Pending, persistedJob.Status);
        Assert.True(File.Exists(absoluteStoragePath));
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
