using System.Text;
using LocalMind.Api.Controllers;
using LocalMind.Infrastructure.Indexing;
using LocalMind.Infrastructure.Options;
using LocalMind.Infrastructure.Persistence;
using LocalMind.Infrastructure.Persistence.Repositories;
using LocalMind.Infrastructure.Storage;
using LocalMind.Modules.AIProviders.Abstractions;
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
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddDocumentsModule();
        services.AddScoped<ISearchService, SearchService>();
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
        services.AddSingleton<IEmbeddingModel, FakeEmbeddingModel>();
        services.AddSingleton<IVectorStore, InMemoryVectorStore>();
        services.AddScoped<DocumentIndexingProcessor>();
        services.AddScoped<DocumentsController>();
        services.AddScoped<SearchController>();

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
            Limit = 3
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
        Assert.NotEmpty(persistedChunks);
        Assert.All(persistedChunks, chunk => Assert.Equal(uploadPayload.DocumentId, chunk.DocumentId));
        Assert.All(persistedChunks, chunk => Assert.False(string.IsNullOrWhiteSpace(chunk.VectorId)));
        Assert.True(File.Exists(absoluteStoragePath));
        Assert.Equal(DocumentStatus.Available, details.Status);
        Assert.Equal(IndexingJobStatus.Completed, details.IndexingJobStatus);
        Assert.Equal(persistedChunks.Count, details.IndexedChunkCount);
        Assert.True(details.IndexingAttemptCount >= 1);
        Assert.NotEmpty(searchResponse.Results);
        Assert.Equal(uploadPayload.DocumentId, searchResponse.Results[0].DocumentId);
        Assert.Contains("semantic search", searchResponse.Results[0].Content, StringComparison.OrdinalIgnoreCase);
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
