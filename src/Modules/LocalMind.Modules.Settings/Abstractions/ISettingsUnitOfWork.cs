namespace LocalMind.Modules.Settings.Abstractions;

public interface ISettingsUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
