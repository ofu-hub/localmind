using LocalMind.Modules.Settings.Abstractions;
using LocalMind.Modules.Settings.Domain;
using Microsoft.Extensions.Logging;

namespace LocalMind.Modules.Settings.Application;

public sealed class AiSettingsService(
    IAiSettingsRepository repository,
    ISettingsUnitOfWork unitOfWork,
    IAiDefaultsProvider defaultsProvider,
    TimeProvider timeProvider,
    ILogger<AiSettingsService> logger) : IAiSettingsService, IAiSettingsResolver
{
    private static readonly HashSet<string> SupportedProviders = new(StringComparer.OrdinalIgnoreCase)
    {
        "ollama"
    };

    public async Task<AiSettingsResponse> GetAsync(CancellationToken cancellationToken)
    {
        var settings = await repository.GetAsync(cancellationToken);
        if (settings is null)
        {
            var defaults = defaultsProvider.GetDefaults();
            logger.LogInformation("Returning default AI settings from configuration.");
            return new AiSettingsResponse(
                defaults.ChatProvider,
                defaults.ChatModel,
                defaults.EmbeddingProvider,
                defaults.EmbeddingModel,
                null,
                false);
        }

        logger.LogInformation("Returning persisted AI settings updated at {UpdatedAtUtc}.", settings.UpdatedAtUtc);
        return Map(settings, true);
    }

    public async Task<AiSettingsResponse> UpsertAsync(UpdateAiSettingsCommand command, CancellationToken cancellationToken)
    {
        Validate(command);

        var settings = await repository.GetAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();

        if (settings is null)
        {
            settings = AiSettings.Create(command.ChatProvider, command.ChatModel, command.EmbeddingProvider, command.EmbeddingModel, now);
            await repository.AddAsync(settings, cancellationToken);
            logger.LogInformation("Persisting AI settings for the first time.");
        }
        else
        {
            settings.Update(command.ChatProvider, command.ChatModel, command.EmbeddingProvider, command.EmbeddingModel, now);
            logger.LogInformation("Updating persisted AI settings.");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(settings, true);
    }

    public async Task<AiSettingsSnapshot> GetEffectiveAsync(CancellationToken cancellationToken)
    {
        var settings = await repository.GetAsync(cancellationToken);
        if (settings is null)
        {
            return defaultsProvider.GetDefaults();
        }

        return new AiSettingsSnapshot(
            settings.ChatProvider,
            settings.ChatModel,
            settings.EmbeddingProvider,
            settings.EmbeddingModel);
    }

    private static AiSettingsResponse Map(AiSettings settings, bool isPersisted)
    {
        return new AiSettingsResponse(
            settings.ChatProvider,
            settings.ChatModel,
            settings.EmbeddingProvider,
            settings.EmbeddingModel,
            settings.UpdatedAtUtc,
            isPersisted);
    }

    private static void Validate(UpdateAiSettingsCommand command)
    {
        ValidateProvider(command.ChatProvider, nameof(command.ChatProvider));
        ValidateProvider(command.EmbeddingProvider, nameof(command.EmbeddingProvider));
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ChatModel);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.EmbeddingModel);
    }

    private static void ValidateProvider(string provider, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(provider))
        {
            throw new ArgumentException("Provider must be specified.", parameterName);
        }

        if (!SupportedProviders.Contains(provider.Trim()))
        {
            throw new ArgumentException($"Unsupported AI provider '{provider}'. Supported providers: ollama.", parameterName);
        }
    }
}
