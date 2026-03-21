using LocalMind.Modules.AIProviders.Abstractions;
using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Search.Abstractions;
using Microsoft.Extensions.Logging;

namespace LocalMind.Modules.Search.Application;

public sealed class SearchService(
    IEmbeddingModel embeddingModel,
    IVectorStore vectorStore,
    IDocumentRepository documentRepository,
    ILogger<SearchService> logger) : ISearchService
{
    private const int DefaultLimit = 5;
    private const int MaxLimit = 20;

    public async Task<SearchResponse> SearchAsync(SearchQuery query, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query.Query);

        var normalizedLimit = query.Limit <= 0 ? DefaultLimit : query.Limit;
        if (normalizedLimit > MaxLimit)
        {
            throw new ArgumentOutOfRangeException(nameof(query), $"Search limit cannot exceed {MaxLimit}.");
        }

        var normalizedQuery = query.Query.Trim();
        var filteredDocumentIds = query.DocumentIds?
            .Where(static documentId => documentId != Guid.Empty)
            .Distinct()
            .ToArray();

        IReadOnlyCollection<Guid>? searchableDocumentIds = null;
        if (filteredDocumentIds is { Length: > 0 })
        {
            searchableDocumentIds = await documentRepository.ListSearchableIdsAsync(filteredDocumentIds, cancellationToken);
            if (searchableDocumentIds.Count == 0)
            {
                logger.LogInformation("Search query '{Query}' returned no searchable documents after filtering.", normalizedQuery);
                return new SearchResponse(normalizedQuery, normalizedLimit, Array.Empty<SearchResultItem>());
            }
        }

        var embeddings = await embeddingModel.GenerateAsync([normalizedQuery], cancellationToken);
        if (embeddings.Count != 1)
        {
            throw new InvalidOperationException("Expected a single embedding vector for the search query.");
        }

        var matches = await vectorStore.SearchAsync(embeddings[0], normalizedLimit, searchableDocumentIds, cancellationToken);
        var activeDocumentIds = await documentRepository.ListSearchableIdsAsync(matches.Select(match => match.DocumentId).Distinct().ToArray(), cancellationToken);
        var results = matches
            .Where(match => activeDocumentIds.Contains(match.DocumentId))
            .Select(match => new SearchResultItem(
                match.DocumentId,
                match.ChunkId,
                match.FileName,
                match.ChunkIndex,
                match.Content,
                match.TextPreview,
                match.Score,
                match.PageNumber,
                match.SectionTitle,
                match.TokenCount,
                match.CharStart,
                match.CharEnd))
            .ToArray();

        logger.LogInformation(
            "Search query '{Query}' completed with {ResultCount} results and limit {Limit}.",
            normalizedQuery,
            results.Length,
            normalizedLimit);

        return new SearchResponse(normalizedQuery, normalizedLimit, results);
    }
}
