namespace LocalMind.Modules.Chat.Application;

public interface IChatService
{
    Task<CreateChatSessionResponse> CreateSessionAsync(CancellationToken cancellationToken);
    Task<ChatSessionResponse?> GetSessionAsync(Guid chatSessionId, CancellationToken cancellationToken);
    Task<ChatMessageResponse?> SendMessageAsync(Guid chatSessionId, PostChatMessageCommand command, CancellationToken cancellationToken);
}
