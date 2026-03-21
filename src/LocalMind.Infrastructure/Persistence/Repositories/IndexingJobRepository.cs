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

    public Task<IndexingJob?> GetByIdAsync(Guid indexingJobId, CancellationToken cancellationToken)
    {
        return dbContext.IndexingJobs.SingleOrDefaultAsync(indexingJob => indexingJob.Id == indexingJobId, cancellationToken);
    }

    public async Task<IndexingJob?> GetLatestForDocumentAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return (await dbContext.IndexingJobs
                .Where(indexingJob => indexingJob.DocumentId == documentId)
                .ToListAsync(cancellationToken))
            .OrderByDescending(indexingJob => indexingJob.CreatedAtUtc)
            .FirstOrDefault();
    }

    public async Task<IReadOnlyDictionary<Guid, IndexingJob>> GetLatestForDocumentsAsync(IReadOnlyCollection<Guid> documentIds, CancellationToken cancellationToken)
    {
        if (documentIds.Count == 0)
        {
            return new Dictionary<Guid, IndexingJob>();
        }

        var jobs = await dbContext.IndexingJobs
            .Where(indexingJob => documentIds.Contains(indexingJob.DocumentId))
            .ToListAsync(cancellationToken);

        return jobs
            .GroupBy(indexingJob => indexingJob.DocumentId)
            .ToDictionary(
                grouping => grouping.Key,
                grouping => grouping.OrderByDescending(indexingJob => indexingJob.CreatedAtUtc).First());
    }

    public Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return dbContext.IndexingJobs
            .Where(indexingJob => indexingJob.DocumentId == documentId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
