using LocalMind.Modules.Settings.Application;

namespace LocalMind.Modules.Settings.Abstractions;

public interface IAiDefaultsProvider
{
    AiSettingsSnapshot GetDefaults();
}
