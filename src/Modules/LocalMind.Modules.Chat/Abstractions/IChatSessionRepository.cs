using LocalMind.Modules.Chat.Domain;

namespace LocalMind.Modules.Chat.Abstractions;

public interface IChatSessionRepository
{
    Task AddAsync(ChatSession chatSession, CancellationToken cancellationToken);
    Task<ChatSession?> GetByIdAsync(Guid chatSessionId, CancellationToken cancellationToken);
}
