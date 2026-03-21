using LocalMind.Modules.AIProviders.Abstractions;
using LocalMind.Modules.Search.Abstractions;

namespace LocalMind.Modules.Search.Application;

public sealed class SearchService(IEmbeddingModel embeddingModel, IVectorStore vectorStore) : ISearchService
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
        var embeddings = await embeddingModel.GenerateAsync([normalizedQuery], cancellationToken);
        if (embeddings.Count != 1)
        {
            throw new InvalidOperationException("Expected a single embedding vector for the search query.");
        }

        var matches = await vectorStore.SearchAsync(embeddings[0], normalizedLimit, cancellationToken);
        var results = matches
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

        return new SearchResponse(normalizedQuery, normalizedLimit, results);
    }
}
