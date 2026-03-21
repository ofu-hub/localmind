using LocalMind.Modules.Indexing.Domain;

namespace LocalMind.Modules.Indexing.Abstractions;

public interface IIndexingJobRepository
{
    Task AddAsync(IndexingJob indexingJob, CancellationToken cancellationToken);
    Task<IndexingJob?> GetLatestForDocumentAsync(Guid documentId, CancellationToken cancellationToken);
    Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken);
}
