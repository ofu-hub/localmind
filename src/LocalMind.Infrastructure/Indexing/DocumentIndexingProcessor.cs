using LocalMind.Infrastructure.Options;
using LocalMind.Infrastructure.Persistence;
using LocalMind.Modules.AIProviders.Abstractions;
using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Abstractions;
using LocalMind.Modules.Indexing.Domain;
using LocalMind.Modules.Search.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalMind.Infrastructure.Indexing;

public sealed class DocumentIndexingProcessor(
    LocalMindDbContext dbContext,
    IFileStorage fileStorage,
    IDocumentContentExtractor contentExtractor,
    ITextChunker textChunker,
    IEmbeddingModel embeddingModel,
    IVectorStore vectorStore,
    IOptions<IndexingWorkerOptions> options,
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

            var stats = CalculateChunkStats(chunkDrafts);
            indexingJob.MarkChunkingCompleted(stats.TotalChunkCount, stats.AverageChunkLengthChars, stats.AverageChunkTokenCount, stats.MaxChunkLengthChars);
            await dbContext.SaveChangesAsync(cancellationToken);

            await dbContext.DocumentChunks
                .Where(documentChunk => documentChunk.DocumentId == document.Id)
                .ExecuteDeleteAsync(cancellationToken);
            await vectorStore.DeleteByDocumentIdAsync(document.Id, cancellationToken);

            var configuredMaxBatchInputs = Math.Max(options.Value.EmbeddingBatchMaxInputs, 1);
            var configuredMaxBatchCharacters = Math.Max(options.Value.EmbeddingBatchMaxCharacters, 1);
            var adaptiveMaxBatchInputs = DetermineAdaptiveMaxBatchInputs(
                configuredMaxBatchInputs,
                configuredMaxBatchCharacters,
                stats.AverageChunkLengthChars);
            var embeddingBatches = BuildEmbeddingBatches(chunkDrafts, adaptiveMaxBatchInputs, configuredMaxBatchCharacters);

            logger.LogInformation(
                "Indexing document {DocumentId} produced {TotalChunkCount} chunks. Avg length {AverageChunkLengthChars} chars, avg tokens {AverageChunkTokenCount}, max length {MaxChunkLengthChars}. Processing {BatchCount} embedding batches with max {AdaptiveMaxBatchInputs} chunks or {MaxBatchCharacters} chars per batch.",
                document.Id,
                stats.TotalChunkCount,
                stats.AverageChunkLengthChars,
                stats.AverageChunkTokenCount,
                stats.MaxChunkLengthChars,
                embeddingBatches.Count,
                adaptiveMaxBatchInputs,
                configuredMaxBatchCharacters);

            indexingJob.MarkEmbeddingStarted();
            await dbContext.SaveChangesAsync(cancellationToken);

            var processedChunkCount = 0;
            for (var batchIndex = 0; batchIndex < embeddingBatches.Count; batchIndex++)
            {
                var batch = embeddingBatches[batchIndex];
                var batchInputs = batch.Select(static chunkDraft => chunkDraft.Content).ToArray();
                var chunkEmbeddings = await embeddingModel.GenerateAsync(batchInputs, cancellationToken);

                if (chunkEmbeddings.Count != batch.Count)
                {
                    throw new InvalidOperationException("Embedding provider returned an unexpected number of vectors.");
                }

                var processedAtUtc = timeProvider.GetUtcNow();
                var documentChunks = new DocumentChunk[batch.Count];
                var vectorizedChunks = new VectorizedDocumentChunk[batch.Count];

                for (var index = 0; index < batch.Count; index++)
                {
                    var chunkDraft = batch[index];
                    var chunk = DocumentChunk.Create(
                        Guid.NewGuid(),
                        document.Id,
                        chunkDraft.ChunkIndex,
                        chunkDraft.TextPreview,
                        chunkDraft.PageNumber,
                        chunkDraft.SectionTitle,
                        chunkDraft.TokenCount,
                        chunkDraft.CharStart,
                        chunkDraft.CharEnd,
                        processedAtUtc);
                    chunk.SetVectorId(chunk.Id.ToString());
                    documentChunks[index] = chunk;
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
                        chunkEmbeddings[index]);
                }

                await vectorStore.UpsertAsync(vectorizedChunks, cancellationToken);
                await dbContext.DocumentChunks.AddRangeAsync(documentChunks, cancellationToken);
                processedChunkCount += batch.Count;
                indexingJob.MarkEmbeddingProgress(processedChunkCount);
                await dbContext.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Processed embedding batch {BatchNumber}/{BatchCount} for document {DocumentId}. Progress {ProcessedChunkCount}/{TotalChunkCount} chunks.",
                    batchIndex + 1,
                    embeddingBatches.Count,
                    document.Id,
                    processedChunkCount,
                    stats.TotalChunkCount);
            }

            var completedAtUtc = timeProvider.GetUtcNow();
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
                await dbContext.DocumentChunks
                    .Where(documentChunk => documentChunk.DocumentId == document.Id)
                    .ExecuteDeleteAsync(CancellationToken.None);
            }
            catch (Exception rollbackException)
            {
                logger.LogWarning(rollbackException, "Failed to rollback stored chunk metadata for document {DocumentId} after indexing failure.", document.Id);
            }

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
            await dbContext.SaveChangesAsync(CancellationToken.None);
            logger.LogError(exception, "Failed to process indexing job {IndexingJobId} for document {DocumentId}.", indexingJob.Id, document.Id);
            return false;
        }
    }

    private static ChunkStats CalculateChunkStats(IReadOnlyList<DocumentChunkDraft> chunkDrafts)
    {
        var totalChunkCount = chunkDrafts.Count;
        var totalChunkLengthChars = chunkDrafts.Sum(chunkDraft => chunkDraft.Content.Length);
        var totalChunkTokenCount = chunkDrafts.Sum(chunkDraft => chunkDraft.TokenCount);
        var averageChunkLengthChars = Math.Max(1, (int)Math.Round(totalChunkLengthChars / (double)totalChunkCount, MidpointRounding.AwayFromZero));
        var averageChunkTokenCount = Math.Max(1, (int)Math.Round(totalChunkTokenCount / (double)totalChunkCount, MidpointRounding.AwayFromZero));
        var maxChunkLengthChars = chunkDrafts.Max(chunkDraft => chunkDraft.Content.Length);

        return new ChunkStats(totalChunkCount, averageChunkLengthChars, averageChunkTokenCount, maxChunkLengthChars);
    }

    private static int DetermineAdaptiveMaxBatchInputs(int configuredMaxBatchInputs, int configuredMaxBatchCharacters, int averageChunkLengthChars)
    {
        var sizeDrivenLimit = Math.Max(1, configuredMaxBatchCharacters / Math.Max(averageChunkLengthChars, 1));
        return Math.Max(1, Math.Min(configuredMaxBatchInputs, sizeDrivenLimit));
    }

    private static IReadOnlyList<IReadOnlyList<DocumentChunkDraft>> BuildEmbeddingBatches(
        IReadOnlyList<DocumentChunkDraft> chunkDrafts,
        int maxBatchInputs,
        int maxBatchCharacters)
    {
        var batches = new List<IReadOnlyList<DocumentChunkDraft>>();
        var currentBatch = new List<DocumentChunkDraft>(Math.Max(1, maxBatchInputs));
        var currentBatchCharacters = 0;

        foreach (var chunkDraft in chunkDrafts)
        {
            var chunkLength = chunkDraft.Content.Length;
            var wouldExceedInputLimit = currentBatch.Count >= maxBatchInputs;
            var wouldExceedCharacterLimit = currentBatch.Count > 0 && currentBatchCharacters + chunkLength > maxBatchCharacters;

            if (wouldExceedInputLimit || wouldExceedCharacterLimit)
            {
                batches.Add(currentBatch.ToArray());
                currentBatch = new List<DocumentChunkDraft>(Math.Max(1, maxBatchInputs));
                currentBatchCharacters = 0;
            }

            currentBatch.Add(chunkDraft);
            currentBatchCharacters += chunkLength;
        }

        if (currentBatch.Count > 0)
        {
            batches.Add(currentBatch.ToArray());
        }

        return batches;
    }

    private sealed record ChunkStats(
        int TotalChunkCount,
        int AverageChunkLengthChars,
        int AverageChunkTokenCount,
        int MaxChunkLengthChars);
}