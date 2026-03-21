using LocalMind.Modules.Chat.Abstractions;

namespace LocalMind.Infrastructure.Persistence.Repositories;

public sealed class ChatUnitOfWork(LocalMindDbContext dbContext) : IChatUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
