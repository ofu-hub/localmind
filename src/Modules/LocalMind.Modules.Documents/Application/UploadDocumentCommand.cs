namespace LocalMind.Modules.Documents.Application;

public sealed class UploadDocumentCommand
{
    public UploadDocumentCommand(string fileName, string contentType, long sizeBytes, Stream content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);

        if (sizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sizeBytes), "Document size must be greater than zero.");
        }

        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        Content = content ?? throw new ArgumentNullException(nameof(content));
    }

    public string FileName { get; }
    public string ContentType { get; }
    public long SizeBytes { get; }
    public Stream Content { get; }
}
