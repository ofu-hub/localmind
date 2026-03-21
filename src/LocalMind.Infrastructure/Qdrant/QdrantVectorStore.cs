using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LocalMind.Infrastructure.Options;
using LocalMind.Modules.Search.Abstractions;
using Microsoft.Extensions.Options;

namespace LocalMind.Infrastructure.Qdrant;

public sealed class QdrantVectorStore : IVectorStore, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _collectionName;
    private readonly JsonSerializerOptions _serializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
    private readonly SemaphoreSlim _collectionLock = new(1, 1);
    private int? _configuredVectorSize;

    public QdrantVectorStore(IOptions<QdrantOptions> options)
    {
        var configuration = options.Value;
        _collectionName = configuration.CollectionName;
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(NormalizeBaseUrl(configuration.Url), UriKind.Absolute)
        };
    }

    public async Task UpsertAsync(IReadOnlyList<VectorizedDocumentChunk> chunks, CancellationToken cancellationToken)
    {
        if (chunks.Count == 0)
        {
            return;
        }

        var vectorSize = chunks[0].Vector.Length;
        if (vectorSize == 0)
        {
            throw new InvalidOperationException("Embedding vector cannot be empty.");
        }

        if (chunks.Any(chunk => chunk.Vector.Length != vectorSize))
        {
            throw new InvalidOperationException("All vectors upserted into Qdrant must have the same dimensionality.");
        }

        await EnsureCollectionAsync(vectorSize, cancellationToken);

        var request = new QdrantUpsertRequest(
            chunks.Select(chunk => new QdrantPoint(
                chunk.ChunkId.ToString(),
                chunk.Vector,
                new QdrantPayload(
                    chunk.ChunkId.ToString(),
                    chunk.DocumentId.ToString(),
                    chunk.FileName,
                    chunk.ChunkIndex,
                    chunk.Content,
                    chunk.TextPreview,
                    chunk.PageNumber,
                    chunk.SectionTitle,
                    chunk.TokenCount,
                    chunk.CharStart,
                    chunk.CharEnd)))
            .ToArray());

        using var response = await _httpClient.PutAsJsonAsync($"collections/{_collectionName}/points?wait=true", request, _serializerOptions, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response, cancellationToken);
        }
    }

    public async Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken)
    {
        if (!await CollectionExistsAsync(cancellationToken))
        {
            return;
        }

        var request = new QdrantDeletePointsRequest(
            new QdrantFilter([
                new QdrantMatchCondition("document_id", new QdrantMatch(documentId.ToString()), null)
            ],
            null));

        using var response = await _httpClient.PostAsJsonAsync($"collections/{_collectionName}/points/delete?wait=true", request, _serializerOptions, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response, cancellationToken);
        }
    }

    public async Task<IReadOnlyList<SemanticSearchMatch>> SearchAsync(float[] vector, int limit, IReadOnlyCollection<Guid>? documentIds, CancellationToken cancellationToken)
    {
        if (limit <= 0 || vector.Length == 0)
        {
            return Array.Empty<SemanticSearchMatch>();
        }

        if (!await CollectionExistsAsync(cancellationToken))
        {
            return Array.Empty<SemanticSearchMatch>();
        }

        var filter = BuildDocumentFilter(documentIds);
        var request = new QdrantSearchRequest(vector, limit, true, false, filter);
        using var response = await _httpClient.PostAsJsonAsync($"collections/{_collectionName}/points/search", request, _serializerOptions, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return Array.Empty<SemanticSearchMatch>();
        }

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response, cancellationToken);
        }

        var payload = await response.Content.ReadFromJsonAsync<QdrantSearchResponse>(_serializerOptions, cancellationToken)
            ?? throw new InvalidOperationException("Qdrant returned an empty search response.");

        return payload.Result?
            .Select(result => new SemanticSearchMatch(
                Guid.Parse(result.Payload.ChunkId),
                Guid.Parse(result.Payload.DocumentId),
                result.Payload.FileName,
                result.Payload.ChunkIndex,
                result.Payload.Content,
                result.Payload.TextPreview,
                result.Score,
                result.Payload.PageNumber,
                result.Payload.SectionTitle,
                result.Payload.TokenCount,
                result.Payload.CharStart,
                result.Payload.CharEnd))
            .ToArray() ?? Array.Empty<SemanticSearchMatch>();
    }

    public void Dispose()
    {
        _collectionLock.Dispose();
        _httpClient.Dispose();
    }

    private async Task EnsureCollectionAsync(int vectorSize, CancellationToken cancellationToken)
    {
        if (_configuredVectorSize == vectorSize)
        {
            return;
        }

        await _collectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_configuredVectorSize == vectorSize)
            {
                return;
            }

            using var response = await _httpClient.GetAsync($"collections/{_collectionName}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                using var createResponse = await _httpClient.PutAsJsonAsync(
                    $"collections/{_collectionName}",
                    new QdrantCreateCollectionRequest(new QdrantVectorsConfig(vectorSize, "Cosine")),
                    _serializerOptions,
                    cancellationToken);

                if (!createResponse.IsSuccessStatusCode)
                {
                    throw await CreateExceptionAsync(createResponse, cancellationToken);
                }

                _configuredVectorSize = vectorSize;
                return;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw await CreateExceptionAsync(response, cancellationToken);
            }

            var existingVectorSize = await ReadVectorSizeAsync(response, cancellationToken);
            if (existingVectorSize != vectorSize)
            {
                throw new InvalidOperationException($"Qdrant collection '{_collectionName}' is configured for vectors of size {existingVectorSize}, but the current embedding model produced vectors of size {vectorSize}.");
            }

            _configuredVectorSize = existingVectorSize;
        }
        finally
        {
            _collectionLock.Release();
        }
    }

    private async Task<bool> CollectionExistsAsync(CancellationToken cancellationToken)
    {
        if (_configuredVectorSize.HasValue)
        {
            return true;
        }

        using var response = await _httpClient.GetAsync($"collections/{_collectionName}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response, cancellationToken);
        }

        _configuredVectorSize = await ReadVectorSizeAsync(response, cancellationToken);
        return true;
    }

    private static QdrantFilter? BuildDocumentFilter(IReadOnlyCollection<Guid>? documentIds)
    {
        if (documentIds is not { Count: > 0 })
        {
            return null;
        }

        var conditions = documentIds
            .Distinct()
            .Select(documentId => new QdrantMatchCondition("document_id", new QdrantMatch(documentId.ToString()), null))
            .ToArray();

        return new QdrantFilter(null, conditions);
    }

    private static async Task<int> ReadVectorSizeAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(contentStream, cancellationToken: cancellationToken);
        return document.RootElement
            .GetProperty("result")
            .GetProperty("config")
            .GetProperty("params")
            .GetProperty("vectors")
            .GetProperty("size")
            .GetInt32();
    }

    private static async Task<InvalidOperationException> CreateExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return new InvalidOperationException($"Qdrant request failed with status {(int)response.StatusCode}: {body}");
    }

    private static string NormalizeBaseUrl(string baseUrl)
    {
        return baseUrl.EndsWith('/') ? baseUrl : $"{baseUrl}/";
    }

    private sealed record QdrantCreateCollectionRequest(QdrantVectorsConfig Vectors);
    private sealed record QdrantVectorsConfig(int Size, string Distance);
    private sealed record QdrantUpsertRequest(IReadOnlyList<QdrantPoint> Points);
    private sealed record QdrantPoint(string Id, float[] Vector, QdrantPayload Payload);
    private sealed record QdrantPayload(
        string ChunkId,
        string DocumentId,
        string FileName,
        int ChunkIndex,
        string Content,
        string TextPreview,
        int? PageNumber,
        string? SectionTitle,
        int TokenCount,
        int CharStart,
        int CharEnd);
    private sealed record QdrantDeletePointsRequest(QdrantFilter Filter);
    private sealed record QdrantFilter(IReadOnlyList<QdrantMatchCondition>? Must, IReadOnlyList<QdrantMatchCondition>? Should);
    private sealed record QdrantMatchCondition(string Key, QdrantMatch Match, object? Range);
    private sealed record QdrantMatch(string Value);
    private sealed record QdrantSearchRequest(float[] Vector, int Limit, bool WithPayload, bool WithVector, QdrantFilter? Filter);
    private sealed record QdrantSearchResponse(IReadOnlyList<QdrantSearchResult>? Result);
    private sealed record QdrantSearchResult(double Score, QdrantPayload Payload);
}
