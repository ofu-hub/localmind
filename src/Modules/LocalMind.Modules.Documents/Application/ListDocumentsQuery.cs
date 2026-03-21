using LocalMind.Modules.Documents.Domain;

namespace LocalMind.Modules.Documents.Application;

public sealed record ListDocumentsQuery(
    int Page = 1,
    int PageSize = 20,
    string? Query = null,
    DocumentStatus? Status = null);
