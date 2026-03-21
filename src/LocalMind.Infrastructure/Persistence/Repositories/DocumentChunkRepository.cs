using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Documents.Domain;
using Microsoft.EntityFrameworkCore;

namespace LocalMind.Infrastructure.Persistence.Repositories;

public sealed class DocumentChunkRepository(LocalMindDbContext dbContext) : IDocumentChunkRepository
{
    public async Task AddRangeAsync(IReadOnlyCollection<DocumentChunk> chunks, CancellationToken cancellationToken)
    {
        if (chunks.Count == 0)
        {
            return;
        }

        await dbContext.DocumentChunks.AddRangeAsync(chunks, cancellationToken);
    }

    public Task<int> CountByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return dbContext.DocumentChunks.CountAsync(documentChunk => documentChunk.DocumentId == documentId, cancellationToken);
    }

    public Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return dbContext.DocumentChunks
            .Where(documentChunk => documentChunk.DocumentId == documentId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}