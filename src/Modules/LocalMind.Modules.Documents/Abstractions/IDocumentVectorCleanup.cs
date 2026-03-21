namespace LocalMind.Modules.Documents.Abstractions;

public interface IDocumentVectorCleanup
{
    Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken);
}
