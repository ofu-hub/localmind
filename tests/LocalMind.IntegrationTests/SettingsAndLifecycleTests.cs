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
using LocalMind.Modules.Indexing.Application;
using LocalMind.Modules.Indexing.Domain;
using LocalMind.Modules.Search.Abstractions;
using LocalMind.Modules.Search.Application;
using LocalMind.Modules.Settings;
using LocalMind.Modules.Settings.Abstractions;
using LocalMind.Modules.Settings.Application;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LocalMind.IntegrationTests;

public sealed class SettingsAndLifecycleTests : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly string _storageRootPath = Path.Combine(Path.GetTempPath(), "localmind-tests", Guid.NewGuid().ToString("N"));

    public SettingsAndLifecycleTests()
    {
        _connection.Open();
    }

    [Fact]
    public async Task Settings_delete_reindex_and_operator_endpoints_should_keep_runtime_state_consistent()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddDocumentsModule();
        services.AddSettingsModule();
        services.AddScoped<ISearchService, SearchService>();
        services.AddScoped<IIndexingJobQueryService, IndexingJobQueryService>();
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
        services.AddScoped<SettingsController>();
        services.AddScoped<IndexingJobsController>();

        await using var serviceProvider = services.BuildServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LocalMindDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var documentsController = scope.ServiceProvider.GetRequiredService<DocumentsController>();
        var searchController = scope.ServiceProvider.GetRequiredService<SearchController>();
        var settingsController = scope.ServiceProvider.GetRequiredService<SettingsController>();
        var indexingJobsController = scope.ServiceProvider.GetRequiredService<IndexingJobsController>();
        var processor = scope.ServiceProvider.GetRequiredService<DocumentIndexingProcessor>();

        var initialSettingsResult = await settingsController.GetAsync(CancellationToken.None);
        var initialSettingsOk = Assert.IsType<OkObjectResult>(initialSettingsResult.Result);
        var initialSettings = Assert.IsType<AiSettingsResponse>(initialSettingsOk.Value);
        Assert.False(initialSettings.IsPersisted);
        Assert.Equal("ollama", initialSettings.ChatProvider);

        var updatedSettingsResult = await settingsController.PutAsync(new UpdateAiSettingsRequest
        {
            ChatProvider = "ollama",
            ChatModel = "qwen2.5:3b-instruct",
            EmbeddingProvider = "ollama",
            EmbeddingModel = "nomic-embed-text"
        }, CancellationToken.None);
        var updatedSettingsOk = Assert.IsType<OkObjectResult>(updatedSettingsResult.Result);
        var updatedSettings = Assert.IsType<AiSettingsResponse>(updatedSettingsOk.Value);
        Assert.True(updatedSettings.IsPersisted);
        Assert.Equal("qwen2.5:3b-instruct", updatedSettings.ChatModel);

        var firstDocument = await UploadAsync(documentsController, "alpha.md", "Alpha project note. Saturn melon ledger is the retained phrase.");
        var secondDocument = await UploadAsync(documentsController, "beta.md", "Beta project note. Neptune apricot archive is a different phrase.");

        Assert.True(await processor.ProcessNextPendingAsync(CancellationToken.None));
        Assert.True(await processor.ProcessNextPendingAsync(CancellationToken.None));

        var documentListResult = await documentsController.ListAsync(page: 1, pageSize: 10, cancellationToken: CancellationToken.None);
        var documentListOk = Assert.IsType<OkObjectResult>(documentListResult.Result);
        var documentList = Assert.IsType<DocumentListResponse>(documentListOk.Value);
        Assert.Equal(2, documentList.TotalCount);
        Assert.Equal(2, documentList.Items.Count);

        var filteredSearchResult = await searchController.SearchAsync(new SearchRequest
        {
            Query = "retained phrase",
            Limit = 5,
            DocumentIds = [firstDocument.DocumentId]
        }, CancellationToken.None);
        var filteredSearchOk = Assert.IsType<OkObjectResult>(filteredSearchResult.Result);
        var filteredSearch = Assert.IsType<SearchResponse>(filteredSearchOk.Value);
        Assert.NotEmpty(filteredSearch.Results);
        Assert.All(filteredSearch.Results, result => Assert.Equal(firstDocument.DocumentId, result.DocumentId));

        var deleteResult = await documentsController.DeleteAsync(firstDocument.DocumentId, CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteResult);

        var deletedDocumentResult = await documentsController.GetByIdAsync(firstDocument.DocumentId, CancellationToken.None);
        Assert.IsType<NotFoundResult>(deletedDocumentResult.Result);

        var searchAfterDeleteResult = await searchController.SearchAsync(new SearchRequest
        {
            Query = "retained phrase",
            Limit = 5,
            DocumentIds = [firstDocument.DocumentId]
        }, CancellationToken.None);
        var searchAfterDeleteOk = Assert.IsType<OkObjectResult>(searchAfterDeleteResult.Result);
        var searchAfterDelete = Assert.IsType<SearchResponse>(searchAfterDeleteOk.Value);
        Assert.Empty(searchAfterDelete.Results);

        var reindexResult = await documentsController.ReindexAsync(secondDocument.DocumentId, CancellationToken.None);
        var reindexAccepted = Assert.IsType<AcceptedResult>(reindexResult.Result);
        var reindexPayload = Assert.IsType<DocumentReindexResponse>(reindexAccepted.Value);
        Assert.Equal(IndexingJobStatus.Pending, reindexPayload.IndexingJobStatus);

        var indexingJobResult = await indexingJobsController.GetByIdAsync(reindexPayload.IndexingJobId, CancellationToken.None);
        var indexingJobOk = Assert.IsType<OkObjectResult>(indexingJobResult.Result);
        var indexingJob = Assert.IsType<IndexingJobDetailsResponse>(indexingJobOk.Value);
        Assert.Equal(secondDocument.DocumentId, indexingJob.DocumentId);
        Assert.Equal(IndexingJobStatus.Pending, indexingJob.Status);

        Assert.True(await processor.ProcessNextPendingAsync(CancellationToken.None));

        var secondDocumentDetailsResult = await documentsController.GetByIdAsync(secondDocument.DocumentId, CancellationToken.None);
        var secondDocumentDetailsOk = Assert.IsType<OkObjectResult>(secondDocumentDetailsResult.Result);
        var secondDocumentDetails = Assert.IsType<DocumentDetailsResponse>(secondDocumentDetailsOk.Value);
        Assert.Equal(DocumentStatus.Available, secondDocumentDetails.Status);
        Assert.Equal(IndexingJobStatus.Completed, secondDocumentDetails.IndexingJobStatus);

        Assert.NotNull(await dbContext.AiSettings.SingleOrDefaultAsync());
        Assert.Empty(await dbContext.DocumentChunks.Where(chunk => chunk.DocumentId == firstDocument.DocumentId).ToListAsync());
        Assert.Empty(await dbContext.IndexingJobs.Where(job => job.DocumentId == firstDocument.DocumentId).ToListAsync());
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
