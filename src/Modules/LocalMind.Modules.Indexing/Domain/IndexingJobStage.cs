namespace LocalMind.Modules.Indexing.Domain;

public enum IndexingJobStage
{
    Pending = 1,
    Extracting = 2,
    Chunking = 3,
    Embedding = 4,
    Completed = 5,
    Failed = 6
}