namespace LocalMind.Modules.Chat.Abstractions;

public interface IChatUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
