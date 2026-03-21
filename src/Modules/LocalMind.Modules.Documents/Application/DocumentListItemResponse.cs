using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Domain;

namespace LocalMind.Modules.Documents.Application;

public sealed record DocumentListItemResponse(
    Guid DocumentId,
    string FileName,
    string ContentType,
    long SizeBytes,
    DocumentStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? LastIndexedAtUtc,
    Guid? IndexingJobId,
    IndexingJobStatus? IndexingJobStatus,
    IndexingJobStage? IndexingStage,
    int? IndexingAttemptCount,
    int? IndexingProcessedChunkCount,
    int? IndexingTotalChunkCount,
    DateTimeOffset? IndexingCompletedAtUtc);