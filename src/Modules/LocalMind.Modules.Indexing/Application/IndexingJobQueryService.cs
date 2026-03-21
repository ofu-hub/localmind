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
            "Fetched indexing job {IndexingJobId} with status {Status}, stage {Stage}, and progress {ProcessedChunkCount}/{TotalChunkCount} for document {DocumentId}.",
            indexingJob.Id,
            indexingJob.Status,
            indexingJob.CurrentStage,
            indexingJob.ProcessedChunkCount,
            indexingJob.TotalChunkCount,
            indexingJob.DocumentId);

        return new IndexingJobDetailsResponse(
            indexingJob.Id,
            indexingJob.DocumentId,
            indexingJob.Status,
            indexingJob.CurrentStage,
            indexingJob.AttemptCount,
            indexingJob.ProcessedChunkCount,
            indexingJob.TotalChunkCount,
            indexingJob.AverageChunkLengthChars,
            indexingJob.AverageChunkTokenCount,
            indexingJob.MaxChunkLengthChars,
            indexingJob.CreatedAtUtc,
            indexingJob.StartedAtUtc,
            indexingJob.CompletedAtUtc,
            indexingJob.ErrorCode,
            indexingJob.ErrorMessage);
    }
}