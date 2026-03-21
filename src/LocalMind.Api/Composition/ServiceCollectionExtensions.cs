using LocalMind.Modules.Chat;
using LocalMind.Modules.Chat.Application;
using LocalMind.Modules.Documents;
using LocalMind.Modules.Indexing.Application;
using LocalMind.Modules.Search.Application;
using LocalMind.Modules.Settings;

namespace LocalMind.Api.Composition;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLocalMindModules(this IServiceCollection services)
    {
        services.AddDocumentsModule();
        services.AddChatModule();
        services.AddSettingsModule();
        services.AddScoped<ISearchService, SearchService>();
        services.AddScoped<IIndexingJobQueryService, IndexingJobQueryService>();
        return services;
    }

    public static IServiceCollection AddLocalMindInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        return LocalMind.Infrastructure.DependencyInjection.AddLocalMindInfrastructure(services, configuration);
    }
}
