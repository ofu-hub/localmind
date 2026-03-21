using LocalMind.Modules.Settings.Application;
using Microsoft.Extensions.DependencyInjection;

namespace LocalMind.Modules.Settings;

public static class DependencyInjection
{
    public static IServiceCollection AddSettingsModule(this IServiceCollection services)
    {
        services.AddScoped<AiSettingsService>();
        services.AddScoped<IAiSettingsService>(serviceProvider => serviceProvider.GetRequiredService<AiSettingsService>());
        services.AddScoped<IAiSettingsResolver>(serviceProvider => serviceProvider.GetRequiredService<AiSettingsService>());
        return services;
    }
}
