namespace LocalMind.Modules.Settings.Application;

public sealed record UpdateAiSettingsCommand(
    string ChatProvider,
    string ChatModel,
    string EmbeddingProvider,
    string EmbeddingModel);
