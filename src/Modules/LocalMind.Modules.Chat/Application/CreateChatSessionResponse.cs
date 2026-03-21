namespace LocalMind.Modules.Chat.Application;

public sealed record CreateChatSessionResponse(Guid ChatSessionId, DateTimeOffset CreatedAtUtc);
