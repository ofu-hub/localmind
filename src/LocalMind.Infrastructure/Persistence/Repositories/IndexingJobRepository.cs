using LocalMind.Modules.Indexing.Abstractions;
using LocalMind.Modules.Indexing.Domain;
using Microsoft.EntityFrameworkCore;

namespace LocalMind.Infrastructure.Persistence.Repositories;

public sealed class IndexingJobRepository(LocalMindDbContext dbContext) : IIndexingJobRepository
{
    public Task AddAsync(IndexingJob indexingJob, CancellationToken cancellationToken)
    {
        return dbContext.IndexingJobs.AddAsync(indexingJob, cancellationToken).AsTask();
    }

    public Task<IndexingJob?> GetLatestForDocumentAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return dbContext.IndexingJobs
            .Where(indexingJob => indexingJob.DocumentId == documentId)
            .OrderByDescending(indexingJob => indexingJob.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
