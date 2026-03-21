using LocalMind.Modules.Documents.Abstractions;

namespace LocalMind.Infrastructure.Persistence.Repositories;

public sealed class DocumentsUnitOfWork(LocalMindDbContext dbContext) : IDocumentsUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
