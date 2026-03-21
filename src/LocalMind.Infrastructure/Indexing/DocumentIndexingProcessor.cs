using LocalMind.Infrastructure.Persistence;
using LocalMind.Modules.AIProviders.Abstractions;
using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Abstractions;
using LocalMind.Modules.Indexing.Domain;
using LocalMind.Modules.Search.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LocalMind.Infrastructure.Indexing;

public sealed class DocumentIndexingProcessor(
    LocalMindDbContext dbContext,
    IFileStorage fileStorage,
    IDocumentContentExtractor contentExtractor,
    ITextChunker textChunker,
    IEmbeddingModel embeddingModel,
    IVectorStore vectorStore,
    TimeProvider timeProvider,
    ILogger<DocumentIndexingProcessor> logger)
{
    public async Task<bool> ProcessNextPendingAsync(CancellationToken cancellationToken)
    {
        var indexingJob = (await dbContext.IndexingJobs
                .Where(indexingJob => indexingJob.Status == IndexingJobStatus.Pending)
                .ToListAsync(cancellationToken))
            .OrderBy(indexingJob => indexingJob.CreatedAtUtc)
            .FirstOrDefault();

        if (indexingJob is null)
        {
            return false;
        }

        var document = await dbContext.Documents.SingleAsync(doc => doc.Id == indexingJob.DocumentId, cancellationToken);
        var startedAtUtc = timeProvider.GetUtcNow();
        indexingJob.MarkProcessing(startedAtUtc);
        document.MarkProcessing(startedAtUtc);
        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            await using var contentStream = await fileStorage.OpenReadAsync(document.StoragePath, cancellationToken);
            var extractedSegments = await contentExtractor.ExtractAsync(document.StoredFileName, contentStream, cancellationToken);
            var chunkDrafts = textChunker.Chunk(extractedSegments);

            if (chunkDrafts.Count == 0)
            {
                throw new InvalidOperationException("No textual content could be extracted from the document.");
            }

            var chunkEmbeddings = await embeddingModel.GenerateAsync(
                chunkDrafts.Select(static chunkDraft => chunkDraft.Content).ToArray(),
                cancellationToken);

            if (chunkEmbeddings.Count != chunkDrafts.Count)
            {
                throw new InvalidOperationException("Embedding provider returned an unexpected number of vectors.");
            }

            await dbContext.DocumentChunks
                .Where(documentChunk => documentChunk.DocumentId == document.Id)
                .ExecuteDeleteAsync(cancellationToken);
            await vectorStore.DeleteByDocumentIdAsync(document.Id, cancellationToken);

            var completedAtUtc = timeProvider.GetUtcNow();
            var documentChunks = chunkDrafts
                .Select(chunkDraft => DocumentChunk.Create(
                    Guid.NewGuid(),
                    document.Id,
                    chunkDraft.ChunkIndex,
                    chunkDraft.TextPreview,
                    chunkDraft.PageNumber,
                    chunkDraft.SectionTitle,
                    chunkDraft.TokenCount,
                    chunkDraft.CharStart,
                    chunkDraft.CharEnd,
                    completedAtUtc))
                .ToArray();

            var vectorizedChunks = new VectorizedDocumentChunk[documentChunks.Length];
            for (var index = 0; index < documentChunks.Length; index++)
            {
                var chunk = documentChunks[index];
                var chunkDraft = chunkDrafts[index];
                var embedding = chunkEmbeddings[index];
                chunk.SetVectorId(chunk.Id.ToString());

                vectorizedChunks[index] = new VectorizedDocumentChunk(
                    chunk.Id,
                    chunk.DocumentId,
                    document.OriginalFileName,
                    chunkDraft.ChunkIndex,
                    chunkDraft.Content,
                    chunkDraft.TextPreview,
                    chunkDraft.PageNumber,
                    chunkDraft.SectionTitle,
                    chunkDraft.TokenCount,
                    chunkDraft.CharStart,
                    chunkDraft.CharEnd,
                    embedding);
            }

            await vectorStore.UpsertAsync(vectorizedChunks, cancellationToken);
            await dbContext.DocumentChunks.AddRangeAsync(documentChunks, cancellationToken);
            indexingJob.MarkCompleted(completedAtUtc);
            document.MarkAvailable(completedAtUtc);
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            try
            {
                await vectorStore.DeleteByDocumentIdAsync(document.Id, CancellationToken.None);
            }
            catch (Exception rollbackException)
            {
                logger.LogWarning(rollbackException, "Failed to rollback Qdrant vectors for document {DocumentId} after indexing failure.", document.Id);
            }

            var failedAtUtc = timeProvider.GetUtcNow();
            indexingJob.MarkFailed("document-indexing-failed", exception.Message, failedAtUtc);
            document.MarkFailed(exception.Message, failedAtUtc);
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogError(exception, "Failed to process indexing job {IndexingJobId} for document {DocumentId}.", indexingJob.Id, document.Id);
            return false;
        }
    }
}
