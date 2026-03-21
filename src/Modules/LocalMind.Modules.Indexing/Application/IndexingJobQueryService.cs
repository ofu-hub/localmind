using LocalMind.Modules.Indexing.Abstractions;
using Microsoft.Extensions.Logging;

namespace LocalMind.Modules.Indexing.Application;

public sealed class IndexingJobQueryService(
    IIndexingJobRepository indexingJobRepository,
    ILogger<IndexingJobQueryService> logger) : IIndexingJobQueryService
{
    public async Task<IndexingJobDetailsResponse?> GetByIdAsync(Guid indexingJobId, CancellationToken cancellationToken)
    {
        var indexingJob = await indexingJobRepository.GetByIdAsync(indexingJobId, cancellationToken);
        if (indexingJob is null)
        {
            return null;
        }

        logger.LogInformation(
            "Fetched indexing job {IndexingJobId} with status {Status} for document {DocumentId}.",
            indexingJob.Id,
            indexingJob.Status,
            indexingJob.DocumentId);

        return new IndexingJobDetailsResponse(
            indexingJob.Id,
            indexingJob.DocumentId,
            indexingJob.Status,
            indexingJob.AttemptCount,
            indexingJob.CreatedAtUtc,
            indexingJob.StartedAtUtc,
            indexingJob.CompletedAtUtc,
            indexingJob.ErrorCode,
            indexingJob.ErrorMessage);
    }
}
