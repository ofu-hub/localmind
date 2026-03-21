namespace LocalMind.Modules.Search.Application;

public sealed record SearchResponse(
    string Query,
    int Limit,
    IReadOnlyList<SearchResultItem> Results);
