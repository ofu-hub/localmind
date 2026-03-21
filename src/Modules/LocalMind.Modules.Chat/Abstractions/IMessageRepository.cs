using LocalMind.Modules.Chat.Domain;

namespace LocalMind.Modules.Chat.Abstractions;

public interface IMessageRepository
{
    Task AddAsync(Message message, CancellationToken cancellationToken);
    Task<IReadOnlyList<Message>> ListByChatSessionAsync(Guid chatSessionId, CancellationToken cancellationToken);
}
