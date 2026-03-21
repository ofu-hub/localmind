namespace LocalMind.Modules.Documents.Application;

public sealed record DocumentListResponse(
    int Page,
    int PageSize,
    int TotalCount,
    IReadOnlyList<DocumentListItemResponse> Items);
