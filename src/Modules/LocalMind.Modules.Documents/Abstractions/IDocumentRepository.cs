using LocalMind.Modules.Documents.Domain;

namespace LocalMind.Modules.Documents.Abstractions;

public interface IDocumentRepository
{
    Task AddAsync(Document document, CancellationToken cancellationToken);
    Task<Document?> GetByIdAsync(Guid documentId, CancellationToken cancellationToken);
    Task<int> CountAsync(string? query, DocumentStatus? status, CancellationToken cancellationToken);
    Task<IReadOnlyList<Document>> ListAsync(DocumentListRequest request, CancellationToken cancellationToken);
    Task<IReadOnlySet<Guid>> ListSearchableIdsAsync(IReadOnlyCollection<Guid> documentIds, CancellationToken cancellationToken);
}
