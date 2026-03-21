namespace LocalMind.Modules.Chat.Application;

public sealed record ChatSessionResponse(
    Guid ChatSessionId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<ChatMessageResponse> Messages);
