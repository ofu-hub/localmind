namespace LocalMind.Infrastructure.Options;

public sealed class QdrantOptions
{
    public const string SectionName = "Qdrant";

    public string Url { get; init; } = string.Empty;
    public string CollectionName { get; init; } = string.Empty;
}
