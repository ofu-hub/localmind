using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Domain;

namespace LocalMind.Modules.Documents.Application;

public sealed record DocumentDetailsResponse(
    Guid DocumentId,
    string FileName,
    string ContentType,
    long SizeBytes,
    DocumentStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? LastIndexedAtUtc,
    string? FailureReason,
    int IndexedChunkCount,
    Guid? IndexingJobId,
    IndexingJobStatus? IndexingJobStatus,
    IndexingJobStage? IndexingStage,
    int? IndexingAttemptCount,
    int? IndexingProcessedChunkCount,
    int? IndexingTotalChunkCount,
    int? AverageChunkLengthChars,
    int? AverageChunkTokenCount,
    int? MaxChunkLengthChars,
    DateTimeOffset? IndexingCompletedAtUtc,
    string? IndexingErrorMessage);