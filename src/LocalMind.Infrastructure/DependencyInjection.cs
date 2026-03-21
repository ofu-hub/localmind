using LocalMind.Infrastructure.Indexing;
using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Indexing.Abstractions;
using LocalMind.Infrastructure.Options;
using LocalMind.Infrastructure.Persistence;
using LocalMind.Infrastructure.Persistence.Repositories;
using LocalMind.Infrastructure.Storage;
using LocalMind.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LocalMind.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddLocalMindInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Connection string 'Postgres' is not configured.");

        services.AddSingleton(TimeProvider.System);
        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.RootPath), "Storage root path must be configured.")
            .ValidateOnStart();
        services.AddOptions<IndexingWorkerOptions>()
            .Bind(configuration.GetSection(IndexingWorkerOptions.SectionName));

        services.AddDbContext<LocalMindDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IDocumentChunkRepository, DocumentChunkRepository>();
        services.AddScoped<IIndexingJobRepository, IndexingJobRepository>();
        services.AddScoped<IDocumentsUnitOfWork, DocumentsUnitOfWork>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<IDocumentContentExtractor, DocumentContentExtractor>();
        services.AddScoped<ITextChunker, TextChunker>();
        services.AddScoped<DocumentIndexingProcessor>();
        services.AddHostedService<DocumentIndexingWorker>();
        services.AddHealthChecks().AddDbContextCheck<LocalMindDbContext>("postgres");

        return services;
    }
}