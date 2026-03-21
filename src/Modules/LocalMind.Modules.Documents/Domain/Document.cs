namespace LocalMind.Modules.Documents.Domain;

public sealed class Document
{
    private Document()
    {
    }

    private Document(
        Guid id,
        string originalFileName,
        string storedFileName,
        string contentType,
        string storagePath,
        long sizeBytes,
        string checksum,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        OriginalFileName = originalFileName;
        StoredFileName = storedFileName;
        ContentType = contentType;
        StoragePath = storagePath;
        SizeBytes = sizeBytes;
        Checksum = checksum;
        Status = DocumentStatus.Uploaded;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public string OriginalFileName { get; private set; } = string.Empty;
    public string StoredFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public string StoragePath { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public string Checksum { get; private set; } = string.Empty;
    public DocumentStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public DateTimeOffset? LastIndexedAtUtc { get; private set; }
    public string? FailureReason { get; private set; }

    public static Document Create(
        Guid id,
        string originalFileName,
        string storedFileName,
        string contentType,
        string storagePath,
        long sizeBytes,
        string checksum,
        DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalFileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(storedFileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ArgumentException.ThrowIfNullOrWhiteSpace(storagePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(checksum);

        if (sizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sizeBytes), "Document size must be greater than zero.");
        }

        return new Document(id, originalFileName, storedFileName, contentType, storagePath, sizeBytes, checksum, createdAtUtc);
    }

    public void MarkProcessing(DateTimeOffset updatedAtUtc)
    {
        Status = DocumentStatus.Processing;
        FailureReason = null;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void MarkAvailable(DateTimeOffset updatedAtUtc)
    {
        Status = DocumentStatus.Available;
        FailureReason = null;
        LastIndexedAtUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void MarkFailed(string failureReason, DateTimeOffset updatedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(failureReason);

        Status = DocumentStatus.Failed;
        FailureReason = failureReason;
        UpdatedAtUtc = updatedAtUtc;
    }
}
