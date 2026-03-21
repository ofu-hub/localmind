namespace LocalMind.Modules.Documents.Domain;

public sealed class DocumentChunk
{
    private DocumentChunk()
    {
    }

    private DocumentChunk(
        Guid id,
        Guid documentId,
        int chunkIndex,
        string textPreview,
        int? pageNumber,
        string? sectionTitle,
        int tokenCount,
        int charStart,
        int charEnd,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        DocumentId = documentId;
        ChunkIndex = chunkIndex;
        TextPreview = textPreview;
        PageNumber = pageNumber;
        SectionTitle = sectionTitle;
        TokenCount = tokenCount;
        CharStart = charStart;
        CharEnd = charEnd;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public int ChunkIndex { get; private set; }
    public string TextPreview { get; private set; } = string.Empty;
    public int? PageNumber { get; private set; }
    public string? SectionTitle { get; private set; }
    public int TokenCount { get; private set; }
    public int CharStart { get; private set; }
    public int CharEnd { get; private set; }
    public string? VectorId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static DocumentChunk Create(
        Guid id,
        Guid documentId,
        int chunkIndex,
        string textPreview,
        int? pageNumber,
        string? sectionTitle,
        int tokenCount,
        int charStart,
        int charEnd,
        DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(textPreview);

        if (chunkIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(chunkIndex));
        }

        if (tokenCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tokenCount));
        }

        if (charStart < 0 || charEnd <= charStart)
        {
            throw new ArgumentOutOfRangeException(nameof(charStart), "Chunk position range must be valid.");
        }

        return new DocumentChunk(id, documentId, chunkIndex, textPreview, pageNumber, sectionTitle, tokenCount, charStart, charEnd, createdAtUtc);
    }

    public void SetVectorId(string vectorId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(vectorId);
        VectorId = vectorId;
    }
}
