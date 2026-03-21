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

    public async Task<IndexingJob?> GetLatestForDocumentAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return (await dbContext.IndexingJobs
                .Where(indexingJob => indexingJob.DocumentId == documentId)
                .ToListAsync(cancellationToken))
            .OrderByDescending(indexingJob => indexingJob.CreatedAtUtc)
            .FirstOrDefault();
    }

    public Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return dbContext.IndexingJobs
            .Where(indexingJob => indexingJob.DocumentId == documentId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
