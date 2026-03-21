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
        return dbContext.Documents.SingleOrDefaultAsync(
            document => document.Id == documentId && document.Status != DocumentStatus.Deleted,
            cancellationToken);
    }

    public async Task<IReadOnlySet<Guid>> ListSearchableIdsAsync(IReadOnlyCollection<Guid> documentIds, CancellationToken cancellationToken)
    {
        if (documentIds.Count == 0)
        {
            return new HashSet<Guid>();
        }

        var ids = await dbContext.Documents
            .Where(document => documentIds.Contains(document.Id) && document.Status != DocumentStatus.Deleted)
            .Select(document => document.Id)
            .ToListAsync(cancellationToken);

        return ids.ToHashSet();
    }
}
