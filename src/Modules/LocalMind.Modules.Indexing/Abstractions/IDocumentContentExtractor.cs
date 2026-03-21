namespace LocalMind.Modules.Indexing.Abstractions;

public interface IDocumentContentExtractor
{
    Task<IReadOnlyList<ExtractedDocumentSegment>> ExtractAsync(string fileName, Stream content, CancellationToken cancellationToken);
}