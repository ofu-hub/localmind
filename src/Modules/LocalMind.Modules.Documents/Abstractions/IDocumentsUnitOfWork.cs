namespace LocalMind.Modules.Documents.Abstractions;

public interface IDocumentsUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
