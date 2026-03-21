namespace LocalMind.Modules.Indexing.Abstractions;

public interface ITextChunker
{
    IReadOnlyList<DocumentChunkDraft> Chunk(IReadOnlyList<ExtractedDocumentSegment> segments);
}