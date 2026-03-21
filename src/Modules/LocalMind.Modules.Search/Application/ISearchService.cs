namespace LocalMind.Modules.Search.Application;

public interface ISearchService
{
    Task<SearchResponse> SearchAsync(SearchQuery query, CancellationToken cancellationToken);
}
