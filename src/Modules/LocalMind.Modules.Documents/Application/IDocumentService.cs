namespace LocalMind.Modules.Documents.Application;

public interface IDocumentService
{
    Task<DocumentUploadResponse> UploadAsync(UploadDocumentCommand command, CancellationToken cancellationToken);
    Task<DocumentDetailsResponse?> GetByIdAsync(Guid documentId, CancellationToken cancellationToken);
    Task<DocumentListResponse> ListAsync(ListDocumentsQuery query, CancellationToken cancellationToken);
    Task<DocumentReindexResponse?> ReindexAsync(Guid documentId, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid documentId, CancellationToken cancellationToken);
}
