using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Domain;

namespace LocalMind.Modules.Documents.Application;

public sealed record DocumentReindexResponse(
    Guid DocumentId,
    DocumentStatus Status,
    Guid IndexingJobId,
    IndexingJobStatus IndexingJobStatus,
    DateTimeOffset QueuedAtUtc);
