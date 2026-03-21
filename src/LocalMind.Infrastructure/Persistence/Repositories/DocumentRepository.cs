using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Documents.Domain;
using Microsoft.EntityFrameworkCore;

namespace LocalMind.Infrastructure.Persistence.Repositories;

public sealed class DocumentRepository(LocalMindDbContext dbContext) : IDocumentRepository
{
    public Task AddAsync(Document document, CancellationToken cancellationToken)
    {
        return dbContext.Documents.AddAsync(document, cancellationToken).AsTask();
    }

    public Task<Document?> GetByIdAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return dbContext.Documents.SingleOrDefaultAsync(document => document.Id == documentId, cancellationToken);
    }
}
