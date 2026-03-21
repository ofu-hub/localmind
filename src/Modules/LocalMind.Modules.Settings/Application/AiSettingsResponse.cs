namespace LocalMind.Modules.Settings.Application;

public sealed record AiSettingsResponse(
    string ChatProvider,
    string ChatModel,
    string EmbeddingProvider,
    string EmbeddingModel,
    DateTimeOffset? UpdatedAtUtc,
    bool IsPersisted);
