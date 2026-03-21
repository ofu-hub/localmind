using LocalMind.Modules.Documents.Domain;

namespace LocalMind.Modules.Documents.Abstractions;

public sealed record DocumentListRequest(int Skip, int Take, string? Query, DocumentStatus? Status);
