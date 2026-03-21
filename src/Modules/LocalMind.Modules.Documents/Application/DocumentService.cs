using LocalMind.Modules.Documents.Abstractions;
using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Abstractions;
using LocalMind.Modules.Indexing.Domain;

namespace LocalMind.Modules.Documents.Application;

public sealed class DocumentService : IDocumentService
{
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

    public DocumentService(
        IDocumentRepository documentRepository,
        IDocumentChunkRepository documentChunkRepository,
        IIndexingJobRepository indexingJobRepository,
        IDocumentsUnitOfWork unitOfWork,
        IFileStorage fileStorage,
        IDocumentVectorCleanup documentVectorCleanup,
        TimeProvider timeProvider)
    {
        _documentRepository = documentRepository;
        _documentChunkRepository = documentChunkRepository;
        _indexingJobRepository = indexingJobRepository;
        _unitOfWork = unitOfWork;
        _fileStorage = fileStorage;
        _documentVectorCleanup = documentVectorCleanup;
        _timeProvider = timeProvider;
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
            indexingJob?.AttemptCount,
            indexingJob?.CompletedAtUtc,
            indexingJob?.ErrorMessage);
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

        return new DocumentReindexResponse(document.Id, document.Status, jobId, IndexingJobStatus.Pending, now);
    }

    public async Task<bool> DeleteAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdAsync(documentId, cancellationToken);
        if (document is null)
        {
            return false;
        }

        var now = _timeProvider.GetUtcNow();
        document.MarkDeleted(now);
        await _documentChunkRepository.DeleteByDocumentIdAsync(documentId, cancellationToken);
        await _indexingJobRepository.DeleteByDocumentIdAsync(documentId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _documentVectorCleanup.DeleteByDocumentIdAsync(documentId, cancellationToken);
        await _fileStorage.DeleteAsync(document.StoragePath, cancellationToken);
        return true;
    }
}
