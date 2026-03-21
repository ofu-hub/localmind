using LocalMind.Modules.Settings.Domain;

namespace LocalMind.Modules.Settings.Abstractions;

public interface IAiSettingsRepository
{
    Task<AiSettings?> GetAsync(CancellationToken cancellationToken);
    Task AddAsync(AiSettings settings, CancellationToken cancellationToken);
}
