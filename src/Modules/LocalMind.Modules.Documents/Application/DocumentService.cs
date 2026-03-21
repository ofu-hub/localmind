using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Abstractions;
using LocalMind.Modules.Indexing.Domain;
using Microsoft.Extensions.Logging;

namespace LocalMind.Modules.Documents.Application;

public sealed class DocumentService : IDocumentService
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf",
        ".txt",
        ".md"
    };

    private readonly IDocumentRepository _documentRepository;
    private readonly IDocumentChunkRepository _documentChunkRepository;
    private readonly IIndexingJobRepository _indexingJobRepository;
    private readonly IDocumentsUnitOfWork _unitOfWork;
    private readonly IFileStorage _fileStorage;
    private readonly IDocumentVectorCleanup _documentVectorCleanup;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DocumentService> _logger;

    public DocumentService(
        IDocumentRepository documentRepository,
        IDocumentChunkRepository documentChunkRepository,
        IIndexingJobRepository indexingJobRepository,
        IDocumentsUnitOfWork unitOfWork,
        IFileStorage fileStorage,
        IDocumentVectorCleanup documentVectorCleanup,
        TimeProvider timeProvider,
        ILogger<DocumentService> logger)
    {
        _documentRepository = documentRepository;
        _documentChunkRepository = documentChunkRepository;
        _indexingJobRepository = indexingJobRepository;
        _unitOfWork = unitOfWork;
        _fileStorage = fileStorage;
        _documentVectorCleanup = documentVectorCleanup;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<DocumentUploadResponse> UploadAsync(UploadDocumentCommand command, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(command.FileName);
        if (!AllowedExtensions.Contains(extension))
        {
            throw new ArgumentException($"Unsupported file type '{extension}'. Supported types: PDF, TXT, MD.", nameof(command));
        }

        var documentId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var now = _timeProvider.GetUtcNow();
        var storedFileName = $"{documentId:N}{extension.ToLowerInvariant()}";
        var relativePath = Path.Combine("documents", now.ToString("yyyy"), now.ToString("MM"), now.ToString("dd"), storedFileName)
            .Replace('\\', '/');

        _logger.LogInformation(
            "Uploading document {DocumentId} with file {FileName} and content type {ContentType}.",
            documentId,
            command.FileName,
            command.ContentType);

        try
        {
            var storedFile = await _fileStorage.SaveAsync(relativePath, command.Content, cancellationToken);

            var document = Document.Create(
                documentId,
                command.FileName,
                storedFileName,
                command.ContentType,
                storedFile.StoragePath,
                command.SizeBytes,
                storedFile.Checksum,
                now);

            var indexingJob = IndexingJob.Create(jobId, documentId, now);

            await _documentRepository.AddAsync(document, cancellationToken);
            await _indexingJobRepository.AddAsync(indexingJob, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await _fileStorage.DeleteAsync(relativePath, CancellationToken.None);
            throw;
        }

        _logger.LogInformation(
            "Document {DocumentId} uploaded successfully. Queued indexing job {IndexingJobId}.",
            documentId,
            jobId);

        return new DocumentUploadResponse(documentId, command.FileName, command.ContentType, DocumentStatus.Uploaded, now, jobId, IndexingJobStatus.Pending);
    }

    public async Task<DocumentDetailsResponse?> GetByIdAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdAsync(documentId, cancellationToken);
        if (document is null)
        {
            return null;
        }

        var indexingJob = await _indexingJobRepository.GetLatestForDocumentAsync(documentId, cancellationToken);
        var indexedChunkCount = await _documentChunkRepository.CountByDocumentIdAsync(documentId, cancellationToken);

        return new DocumentDetailsResponse(
            document.Id,
            document.OriginalFileName,
            document.ContentType,
            document.SizeBytes,
            document.Status,
            document.CreatedAtUtc,
            document.UpdatedAtUtc,
            document.LastIndexedAtUtc,
            document.FailureReason,
            indexedChunkCount,
            indexingJob?.Id,
            indexingJob?.Status,
            indexingJob?.CurrentStage,
            indexingJob?.AttemptCount,
            indexingJob?.ProcessedChunkCount,
            indexingJob?.TotalChunkCount,
            indexingJob?.AverageChunkLengthChars,
            indexingJob?.AverageChunkTokenCount,
            indexingJob?.MaxChunkLengthChars,
            indexingJob?.CompletedAtUtc,
            indexingJob?.ErrorMessage);
    }

    public async Task<DocumentListResponse> ListAsync(ListDocumentsQuery query, CancellationToken cancellationToken)
    {
        var page = query.Page <= 0 ? 1 : query.Page;
        var pageSize = query.PageSize <= 0 ? DefaultPageSize : query.PageSize;
        if (pageSize > MaxPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(query), $"Page size cannot exceed {MaxPageSize}.");
        }

        var skip = (page - 1) * pageSize;
        var totalCount = await _documentRepository.CountAsync(query.Query, query.Status, cancellationToken);
        var documents = await _documentRepository.ListAsync(new DocumentListRequest(skip, pageSize, query.Query, query.Status), cancellationToken);
        var latestJobs = await _indexingJobRepository.GetLatestForDocumentsAsync(documents.Select(document => document.Id).ToArray(), cancellationToken);

        _logger.LogInformation(
            "Listed documents page {Page} with page size {PageSize}. Returned {ReturnedCount} of {TotalCount} items.",
            page,
            pageSize,
            documents.Count,
            totalCount);

        var items = documents
            .Select(document =>
            {
                latestJobs.TryGetValue(document.Id, out var indexingJob);
                return new DocumentListItemResponse(
                    document.Id,
                    document.OriginalFileName,
                    document.ContentType,
                    document.SizeBytes,
                    document.Status,
                    document.CreatedAtUtc,
                    document.UpdatedAtUtc,
                    document.LastIndexedAtUtc,
                    indexingJob?.Id,
                    indexingJob?.Status,
                    indexingJob?.CurrentStage,
                    indexingJob?.AttemptCount,
                    indexingJob?.ProcessedChunkCount,
                    indexingJob?.TotalChunkCount,
                    indexingJob?.CompletedAtUtc);
            })
            .ToArray();

        return new DocumentListResponse(page, pageSize, totalCount, items);
    }

    public async Task<DocumentReindexResponse?> ReindexAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdAsync(documentId, cancellationToken);
        if (document is null)
        {
            return null;
        }

        var latestJob = await _indexingJobRepository.GetLatestForDocumentAsync(documentId, cancellationToken);
        if (latestJob?.Status is IndexingJobStatus.Pending or IndexingJobStatus.Processing)
        {
            throw new InvalidOperationException("Document already has an active indexing job.");
        }

        var now = _timeProvider.GetUtcNow();
        var jobId = Guid.NewGuid();
        document.MarkPendingIndexing(now);
        await _indexingJobRepository.AddAsync(IndexingJob.Create(jobId, documentId, now), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Reindex requested for document {DocumentId}. Queued indexing job {IndexingJobId}.",
            documentId,
            jobId);

        return new DocumentReindexResponse(document.Id, document.Status, jobId, IndexingJobStatus.Pending, now);
    }

    public async Task<bool> DeleteAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdAsync(documentId, cancellationToken);
        if (document is null)
        {
            return false;
        }

        _logger.LogInformation("Deleting document {DocumentId} stored as {StoragePath}.", documentId, document.StoragePath);

        var now = _timeProvider.GetUtcNow();
        document.MarkDeleted(now);
        await _documentChunkRepository.DeleteByDocumentIdAsync(documentId, cancellationToken);
        await _indexingJobRepository.DeleteByDocumentIdAsync(documentId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _documentVectorCleanup.DeleteByDocumentIdAsync(documentId, cancellationToken);
        await _fileStorage.DeleteAsync(document.StoragePath, cancellationToken);

        _logger.LogInformation("Document {DocumentId} deleted and cleanup completed.", documentId);
        return true;
    }
}