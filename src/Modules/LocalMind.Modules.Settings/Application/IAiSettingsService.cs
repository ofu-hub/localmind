namespace LocalMind.Modules.Settings.Application;

public interface IAiSettingsService
{
    Task<AiSettingsResponse> GetAsync(CancellationToken cancellationToken);
    Task<AiSettingsResponse> UpsertAsync(UpdateAiSettingsCommand command, CancellationToken cancellationToken);
}
