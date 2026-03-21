namespace LocalMind.Modules.Search.Abstractions;

public interface IVectorStore
{
    Task UpsertAsync(IReadOnlyList<VectorizedDocumentChunk> chunks, CancellationToken cancellationToken);
    Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<SemanticSearchMatch>> SearchAsync(float[] vector, int limit, IReadOnlyCollection<Guid>? documentIds, CancellationToken cancellationToken);
}
