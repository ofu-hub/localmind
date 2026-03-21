namespace LocalMind.Modules.Search.Application;

public sealed record SearchResultItem(
    Guid DocumentId,
    Guid ChunkId,
    string FileName,
    int ChunkIndex,
    string Content,
    string TextPreview,
    double Score,
    int? PageNumber,
    string? SectionTitle,
    int TokenCount,
    int CharStart,
    int CharEnd);
