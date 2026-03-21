using LocalMind.Modules.Documents.Domain;

namespace LocalMind.Modules.Documents.Abstractions;

public interface IDocumentChunkRepository
{
    Task AddRangeAsync(IReadOnlyCollection<DocumentChunk> chunks, CancellationToken cancellationToken);
    Task<int> CountByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken);
    Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken);
}