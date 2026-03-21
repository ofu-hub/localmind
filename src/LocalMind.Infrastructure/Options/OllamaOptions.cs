namespace LocalMind.Infrastructure.Options;

public sealed class OllamaOptions
{
    public const string SectionName = "Ollama";

    public string BaseUrl { get; init; } = string.Empty;
    public string ChatModel { get; init; } = string.Empty;
    public string EmbeddingModel { get; init; } = string.Empty;
    public int ChatRequestTimeoutSeconds { get; init; } = 900;
    public int EmbeddingRequestTimeoutSeconds { get; init; } = 900;
}
