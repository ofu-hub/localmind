namespace LocalMind.Modules.Settings.Domain;

public sealed class AiSettings
{
    public static readonly Guid SingletonId = Guid.Parse("2a398a4b-3be9-4e8b-a73b-fc3e413c1219");

    private AiSettings()
    {
    }

    private AiSettings(
        Guid id,
        string chatProvider,
        string chatModel,
        string embeddingProvider,
        string embeddingModel,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        ChatProvider = chatProvider;
        ChatModel = chatModel;
        EmbeddingProvider = embeddingProvider;
        EmbeddingModel = embeddingModel;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public string ChatProvider { get; private set; } = string.Empty;
    public string ChatModel { get; private set; } = string.Empty;
    public string EmbeddingProvider { get; private set; } = string.Empty;
    public string EmbeddingModel { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static AiSettings Create(
        string chatProvider,
        string chatModel,
        string embeddingProvider,
        string embeddingModel,
        DateTimeOffset createdAtUtc)
    {
        Validate(chatProvider, chatModel, embeddingProvider, embeddingModel);
        return new AiSettings(SingletonId, chatProvider.Trim(), chatModel.Trim(), embeddingProvider.Trim(), embeddingModel.Trim(), createdAtUtc);
    }

    public void Update(
        string chatProvider,
        string chatModel,
        string embeddingProvider,
        string embeddingModel,
        DateTimeOffset updatedAtUtc)
    {
        Validate(chatProvider, chatModel, embeddingProvider, embeddingModel);
        ChatProvider = chatProvider.Trim();
        ChatModel = chatModel.Trim();
        EmbeddingProvider = embeddingProvider.Trim();
        EmbeddingModel = embeddingModel.Trim();
        UpdatedAtUtc = updatedAtUtc;
    }

    private static void Validate(string chatProvider, string chatModel, string embeddingProvider, string embeddingModel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(chatProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(chatModel);
        ArgumentException.ThrowIfNullOrWhiteSpace(embeddingProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(embeddingModel);
    }
}
