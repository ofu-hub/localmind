namespace LocalMind.Modules.Documents.Abstractions;

public interface IFileStorage
{
    Task<StoredFileResult> SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken);
    Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken);
    Task DeleteAsync(string relativePath, CancellationToken cancellationToken);
}