namespace LocalMind.Infrastructure.Options;

public sealed class IndexingWorkerOptions
{
    public const string SectionName = "Indexing";

    public int PollingIntervalSeconds { get; set; } = 2;
    public int ChunkSizeCharacters { get; set; } = 1000;
    public int ChunkOverlapCharacters { get; set; } = 200;
    public int TextPreviewLength { get; set; } = 240;
}