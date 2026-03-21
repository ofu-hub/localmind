using LocalMind.Modules.Chat.Abstractions;
using LocalMind.Modules.Chat.Domain;
using Microsoft.EntityFrameworkCore;

namespace LocalMind.Infrastructure.Persistence.Repositories;

public sealed class MessageRepository(LocalMindDbContext dbContext) : IMessageRepository
{
    public Task AddAsync(Message message, CancellationToken cancellationToken)
    {
        return dbContext.Messages.AddAsync(message, cancellationToken).AsTask();
    }

    public async Task<IReadOnlyList<Message>> ListByChatSessionAsync(Guid chatSessionId, CancellationToken cancellationToken)
    {
        return (await dbContext.Messages
                .Where(message => message.ChatSessionId == chatSessionId)
                .ToListAsync(cancellationToken))
            .OrderBy(message => message.CreatedAtUtc)
            .ToArray();
    }
}
