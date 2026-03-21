namespace LocalMind.Modules.Documents.Application;

public interface IDocumentService
{
    Task<DocumentUploadResponse> UploadAsync(UploadDocumentCommand command, CancellationToken cancellationToken);
    Task<DocumentDetailsResponse?> GetByIdAsync(Guid documentId, CancellationToken cancellationToken);
}
