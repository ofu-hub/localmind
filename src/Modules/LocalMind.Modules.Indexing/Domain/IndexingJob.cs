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
        CurrentStage = IndexingJobStage.Pending;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public IndexingJobStatus Status { get; private set; }
    public IndexingJobStage CurrentStage { get; private set; }
    public int AttemptCount { get; private set; }
    public int? TotalChunkCount { get; private set; }
    public int? ProcessedChunkCount { get; private set; }
    public int? AverageChunkLengthChars { get; private set; }
    public int? AverageChunkTokenCount { get; private set; }
    public int? MaxChunkLengthChars { get; private set; }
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
        CurrentStage = IndexingJobStage.Extracting;
        StartedAtUtc = startedAtUtc;
        CompletedAtUtc = null;
        ErrorCode = null;
        ErrorMessage = null;
        AttemptCount++;
        TotalChunkCount = null;
        ProcessedChunkCount = 0;
        AverageChunkLengthChars = null;
        AverageChunkTokenCount = null;
        MaxChunkLengthChars = null;
    }

    public void MarkChunkingCompleted(int totalChunkCount, int averageChunkLengthChars, int averageChunkTokenCount, int maxChunkLengthChars)
    {
        if (totalChunkCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalChunkCount));
        }

        CurrentStage = IndexingJobStage.Chunking;
        TotalChunkCount = totalChunkCount;
        ProcessedChunkCount = 0;
        AverageChunkLengthChars = averageChunkLengthChars;
        AverageChunkTokenCount = averageChunkTokenCount;
        MaxChunkLengthChars = maxChunkLengthChars;
    }

    public void MarkEmbeddingStarted()
    {
        CurrentStage = IndexingJobStage.Embedding;
        ProcessedChunkCount ??= 0;
    }

    public void MarkEmbeddingProgress(int processedChunkCount)
    {
        if (processedChunkCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(processedChunkCount));
        }

        CurrentStage = IndexingJobStage.Embedding;
        ProcessedChunkCount = TotalChunkCount.HasValue
            ? Math.Min(processedChunkCount, TotalChunkCount.Value)
            : processedChunkCount;
    }

    public void MarkCompleted(DateTimeOffset completedAtUtc)
    {
        Status = IndexingJobStatus.Completed;
        CurrentStage = IndexingJobStage.Completed;
        CompletedAtUtc = completedAtUtc;
        ErrorCode = null;
        ErrorMessage = null;
        if (TotalChunkCount.HasValue)
        {
            ProcessedChunkCount = TotalChunkCount.Value;
        }
    }

    public void MarkFailed(string errorCode, string errorMessage, DateTimeOffset completedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);

        Status = IndexingJobStatus.Failed;
        CurrentStage = IndexingJobStage.Failed;
        CompletedAtUtc = completedAtUtc;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }
}