using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Search.Abstractions;

namespace LocalMind.Infrastructure.Qdrant;

public sealed class DocumentVectorCleanup(IVectorStore vectorStore) : IDocumentVectorCleanup
{
    public Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return vectorStore.DeleteByDocumentIdAsync(documentId, cancellationToken);
    }
}
