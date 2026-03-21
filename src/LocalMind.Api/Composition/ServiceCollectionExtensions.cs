using LocalMind.Modules.Documents;

namespace LocalMind.Api.Composition;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLocalMindModules(this IServiceCollection services)
    {
        services.AddDocumentsModule();
        return services;
    }

    public static IServiceCollection AddLocalMindInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        return LocalMind.Infrastructure.DependencyInjection.AddLocalMindInfrastructure(services, configuration);
    }
}