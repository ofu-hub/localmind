namespace LocalMind.Infrastructure.Options;

public sealed class IndexingWorkerOptions
{
    public const string SectionName = "Indexing";

    public int PollingIntervalSeconds { get; set; } = 2;
    public int SimulatedProcessingDelayMilliseconds { get; set; } = 50;
}
