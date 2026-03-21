namespace LocalMind.Modules.Indexing.Abstractions;

public sealed record DocumentChunkDraft(
    int ChunkIndex,
    string Content,
    string TextPreview,
    int? PageNumber,
    string? SectionTitle,
    int TokenCount,
    int CharStart,
    int CharEnd);