namespace LocalMind.Modules.Settings.Application;

public interface IAiSettingsResolver
{
    Task<AiSettingsSnapshot> GetEffectiveAsync(CancellationToken cancellationToken);
}
