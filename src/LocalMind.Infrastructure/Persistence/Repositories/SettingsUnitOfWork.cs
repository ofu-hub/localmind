using LocalMind.Modules.Settings.Abstractions;

namespace LocalMind.Infrastructure.Persistence.Repositories;

public sealed class SettingsUnitOfWork(LocalMindDbContext dbContext) : ISettingsUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
