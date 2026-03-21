using LocalMind.Modules.Indexing.Domain;

namespace LocalMind.Modules.Indexing.Application;

public sealed record IndexingJobDetailsResponse(
    Guid IndexingJobId,
    Guid DocumentId,
    IndexingJobStatus Status,
    int AttemptCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? ErrorCode,
    string? ErrorMessage);
