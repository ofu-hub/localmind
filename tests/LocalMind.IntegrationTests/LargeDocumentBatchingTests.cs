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
using LocalMind.Modules.Indexing.Abstractions;
using LocalMind.Modules.Indexing.Domain;
using LocalMind.Modules.Search.Abstractions;
using LocalMind.Modules.Settings;
using LocalMind.Modules.Settings.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalMind.IntegrationTests;

public sealed class LargeDocumentBatchingTests : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly string _storageRootPath = Path.Combine(Path.GetTempPath(), "localmind-tests", Guid.NewGuid().ToString("N"));

    public LargeDocumentBatchingTests()
    {
        _connection.Open();
    }

    [Fact]
    public async Task Indexing_should_split_embeddings_into_multiple_batches_and_track_progress_metrics()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddDocumentsModule();
        services.AddSettingsModule();
        services.AddSingleton(TimeProvider.System);
        services.Configure<StorageOptions>(options => options.RootPath = _storageRootPath);
        services.Configure<IndexingWorkerOptions>(options =>
        {
            options.PollingIntervalSeconds = 1;
            options.ChunkSizeCharacters = 40;
            options.ChunkOverlapCharacters = 10;
            options.TextPreviewLength = 24;
            options.EmbeddingBatchMaxInputs = 3;
            options.EmbeddingBatchMaxCharacters = 90;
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
        services.AddSingleton<RecordingEmbeddingModel>();
        services.AddSingleton<LocalMind.Modules.AIProviders.Abstractions.IEmbeddingModel>(serviceProvider => serviceProvider.GetRequiredService<RecordingEmbeddingModel>());
        services.AddSingleton<IVectorStore, InMemoryVectorStore>();
        services.AddScoped<DocumentIndexingProcessor>();
        services.AddScoped<DocumentsController>();

        await using var serviceProvider = services.BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LocalMindDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var documentsController = scope.ServiceProvider.GetRequiredService<DocumentsController>();
        var processor = scope.ServiceProvider.GetRequiredService<DocumentIndexingProcessor>();
        var embeddingModel = scope.ServiceProvider.GetRequiredService<RecordingEmbeddingModel>();

        var content = string.Join(' ', Enumerable.Repeat("alpha beta gamma delta epsilon zeta eta theta iota kappa lambda mu", 24));
        var contentBytes = Encoding.UTF8.GetBytes(content);
        await using var contentStream = new MemoryStream(contentBytes);
        var formFile = new FormFile(contentStream, 0, contentBytes.Length, "file", "large.txt")
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/plain"
        };

        var uploadResult = await documentsController.UploadAsync(new UploadDocumentRequest { File = formFile }, CancellationToken.None);
        var createdResult = Assert.IsType<CreatedAtRouteResult>(uploadResult.Result);
        var uploadPayload = Assert.IsType<DocumentUploadResponse>(createdResult.Value);

        var processed = await processor.ProcessNextPendingAsync(CancellationToken.None);
        Assert.True(processed);

        var indexingJob = await dbContext.IndexingJobs.SingleAsync(job => job.Id == uploadPayload.IndexingJobId);
        Assert.Equal(IndexingJobStatus.Completed, indexingJob.Status);
        Assert.Equal(IndexingJobStage.Completed, indexingJob.CurrentStage);
        Assert.NotNull(indexingJob.TotalChunkCount);
        Assert.NotNull(indexingJob.ProcessedChunkCount);
        Assert.Equal(indexingJob.TotalChunkCount, indexingJob.ProcessedChunkCount);
        Assert.True(indexingJob.AverageChunkLengthChars > 0);
        Assert.True(indexingJob.AverageChunkTokenCount > 0);
        Assert.True(indexingJob.MaxChunkLengthChars > 0);

        Assert.True(embeddingModel.BatchSizes.Count > 1);
        Assert.All(embeddingModel.BatchSizes, batchSize => Assert.InRange(batchSize, 1, 3));
        Assert.All(embeddingModel.BatchCharacterCounts, batchCharacters => Assert.InRange(batchCharacters, 1, 90));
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