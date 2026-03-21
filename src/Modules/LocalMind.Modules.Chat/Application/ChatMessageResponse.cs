using LocalMind.Modules.Chat.Domain;

namespace LocalMind.Modules.Chat.Application;

public sealed record ChatMessageResponse(
    Guid MessageId,
    MessageRole Role,
    string Content,
    IReadOnlyList<ChatMessageCitation> Citations,
    string? Provider,
    string? Model,
    DateTimeOffset CreatedAtUtc);
