using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Domain;

namespace LocalMind.Modules.Documents.Application;

public sealed record DocumentUploadResponse(
    Guid DocumentId,
    string FileName,
    string ContentType,
    DocumentStatus Status,
    DateTimeOffset CreatedAtUtc,
    Guid IndexingJobId,
    IndexingJobStatus IndexingJobStatus);
