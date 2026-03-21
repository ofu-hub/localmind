using LocalMind.Infrastructure.Indexing;
using LocalMind.Infrastructure.Ollama;
using LocalMind.Infrastructure.Options;
using LocalMind.Infrastructure.Persistence;
using LocalMind.Infrastructure.Persistence.Repositories;
using LocalMind.Infrastructure.Qdrant;
using LocalMind.Infrastructure.Storage;
using LocalMind.Infrastructure.Workers;
using LocalMind.Modules.AIProviders.Abstractions;
using LocalMind.Modules.Chat.Abstractions;
using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Indexing.Abstractions;
using LocalMind.Modules.Search.Abstractions;
using LocalMind.Modules.Settings.Abstractions;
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
        services.AddOptions<QdrantOptions>()
            .Bind(configuration.GetSection(QdrantOptions.SectionName))
            .Validate(options => Uri.TryCreate(options.Url, UriKind.Absolute, out _), "Qdrant URL must be configured as an absolute URI.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.CollectionName), "Qdrant collection name must be configured.")
            .ValidateOnStart();
        services.AddOptions<OllamaOptions>()
            .Bind(configuration.GetSection(OllamaOptions.SectionName))
            .Validate(options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _), "Ollama base URL must be configured as an absolute URI.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.EmbeddingModel), "Ollama embedding model must be configured.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.ChatModel), "Ollama chat model must be configured.")
            .ValidateOnStart();

        services.AddDbContext<LocalMindDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IChatSessionRepository, ChatSessionRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IChatUnitOfWork, ChatUnitOfWork>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IDocumentChunkRepository, DocumentChunkRepository>();
        services.AddScoped<IIndexingJobRepository, IndexingJobRepository>();
        services.AddScoped<IDocumentsUnitOfWork, DocumentsUnitOfWork>();
        services.AddScoped<IAiSettingsRepository, AiSettingsRepository>();
        services.AddScoped<ISettingsUnitOfWork, SettingsUnitOfWork>();
        services.AddSingleton<IAiDefaultsProvider, OllamaDefaultsProvider>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<IDocumentVectorCleanup, DocumentVectorCleanup>();
        services.AddScoped<IDocumentContentExtractor, DocumentContentExtractor>();
        services.AddScoped<ITextChunker, TextChunker>();
        services.AddScoped<IEmbeddingModel, OllamaEmbeddingModel>();
        services.AddScoped<IChatModel, OllamaChatModel>();
        services.AddSingleton<IVectorStore, QdrantVectorStore>();
        services.AddScoped<DocumentIndexingProcessor>();
        services.AddHostedService<DocumentIndexingWorker>();
        services.AddHealthChecks().AddDbContextCheck<LocalMindDbContext>("postgres");

        return services;
    }
}
