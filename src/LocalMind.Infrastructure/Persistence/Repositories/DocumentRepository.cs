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

    public Task<int> CountAsync(string? query, DocumentStatus? status, CancellationToken cancellationToken)
    {
        return BuildQuery(query, status).CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Document>> ListAsync(DocumentListRequest request, CancellationToken cancellationToken)
    {
        var documents = await BuildQuery(request.Query, request.Status).ToListAsync(cancellationToken);
        return documents
            .OrderByDescending(document => document.CreatedAtUtc)
            .Skip(request.Skip)
            .Take(request.Take)
            .ToArray();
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

    private IQueryable<Document> BuildQuery(string? query, DocumentStatus? status)
    {
        var documents = dbContext.Documents
            .Where(document => document.Status != DocumentStatus.Deleted);

        if (status.HasValue)
        {
            documents = documents.Where(document => document.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var normalizedQuery = query.Trim();
            documents = documents.Where(document => EF.Functions.Like(document.OriginalFileName, $"%{normalizedQuery}%"));
        }

        return documents;
    }
}
