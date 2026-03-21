using Microsoft.Extensions.DependencyInjection;
using LocalMind.Modules.Documents.Application;

namespace LocalMind.Modules.Documents;

public static class DependencyInjection
{
    public static IServiceCollection AddDocumentsModule(this IServiceCollection services)
    {
        services.AddScoped<IDocumentService, DocumentService>();
        return services;
    }
}
