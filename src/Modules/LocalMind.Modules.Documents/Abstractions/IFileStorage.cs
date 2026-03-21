namespace LocalMind.Modules.Documents.Abstractions;

public interface IFileStorage
{
    Task<StoredFileResult> SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken);
    Task DeleteAsync(string relativePath, CancellationToken cancellationToken);
}
