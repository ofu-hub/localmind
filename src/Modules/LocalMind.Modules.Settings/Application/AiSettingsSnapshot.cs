namespace LocalMind.Modules.Settings.Application;

public sealed record AiSettingsSnapshot(
    string ChatProvider,
    string ChatModel,
    string EmbeddingProvider,
    string EmbeddingModel);
