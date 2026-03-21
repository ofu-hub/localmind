namespace LocalMind.Modules.Chat.Application;

public sealed record ChatMessageCitation(
    Guid DocumentId,
    string FileName,
    Guid ChunkId,
    int ChunkIndex,
    string Snippet,
    int? PageNumber,
    string? SectionTitle);
