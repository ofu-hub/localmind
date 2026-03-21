using LocalMind.Modules.Settings.Abstractions;
using LocalMind.Modules.Settings.Domain;
using Microsoft.EntityFrameworkCore;

namespace LocalMind.Infrastructure.Persistence.Repositories;

public sealed class AiSettingsRepository(LocalMindDbContext dbContext) : IAiSettingsRepository
{
    public Task<AiSettings?> GetAsync(CancellationToken cancellationToken)
    {
        return dbContext.AiSettings.SingleOrDefaultAsync(settings => settings.Id == AiSettings.SingletonId, cancellationToken);
    }

    public Task AddAsync(AiSettings settings, CancellationToken cancellationToken)
    {
        return dbContext.AiSettings.AddAsync(settings, cancellationToken).AsTask();
    }
}
