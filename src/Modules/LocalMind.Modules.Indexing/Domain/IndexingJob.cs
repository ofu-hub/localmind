namespace LocalMind.Modules.Indexing.Domain;

public sealed class IndexingJob
{
    private IndexingJob()
    {
    }

    private IndexingJob(Guid id, Guid documentId, DateTimeOffset createdAtUtc)
    {
        Id = id;
        DocumentId = documentId;
        Status = IndexingJobStatus.Pending;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public IndexingJobStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? ErrorCode { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static IndexingJob Create(Guid id, Guid documentId, DateTimeOffset createdAtUtc)
    {
        return new IndexingJob(id, documentId, createdAtUtc);
    }

    public void MarkProcessing(DateTimeOffset startedAtUtc)
    {
        Status = IndexingJobStatus.Processing;
        StartedAtUtc = startedAtUtc;
        CompletedAtUtc = null;
        ErrorCode = null;
        ErrorMessage = null;
        AttemptCount++;
    }

    public void MarkCompleted(DateTimeOffset completedAtUtc)
    {
        Status = IndexingJobStatus.Completed;
        CompletedAtUtc = completedAtUtc;
        ErrorCode = null;
        ErrorMessage = null;
    }

    public void MarkFailed(string errorCode, string errorMessage, DateTimeOffset completedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);

        Status = IndexingJobStatus.Failed;
        CompletedAtUtc = completedAtUtc;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }
}
