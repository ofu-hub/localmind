namespace LocalMind.Modules.Indexing.Application;

public interface IIndexingJobQueryService
{
    Task<IndexingJobDetailsResponse?> GetByIdAsync(Guid indexingJobId, CancellationToken cancellationToken);
}
