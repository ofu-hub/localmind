using LocalMind.Modules.Indexing.Domain;

namespace LocalMind.Modules.Indexing.Application;

public sealed record IndexingJobDetailsResponse(
    Guid IndexingJobId,
    Guid DocumentId,
    IndexingJobStatus Status,
    IndexingJobStage CurrentStage,
    int AttemptCount,
    int? ProcessedChunkCount,
    int? TotalChunkCount,
    int? AverageChunkLengthChars,
    int? AverageChunkTokenCount,
    int? MaxChunkLengthChars,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? ErrorCode,
    string? ErrorMessage);