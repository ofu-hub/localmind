namespace LocalMind.Modules.Search.Abstractions;

public sealed record VectorizedDocumentChunk(
    Guid ChunkId,
    Guid DocumentId,
    string FileName,
    int ChunkIndex,
    string Content,
    string TextPreview,
    int? PageNumber,
    string? SectionTitle,
    int TokenCount,
    int CharStart,
    int CharEnd,
    float[] Vector);
