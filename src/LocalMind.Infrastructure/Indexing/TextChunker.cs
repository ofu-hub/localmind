using System.Text.RegularExpressions;
using LocalMind.Infrastructure.Options;
using LocalMind.Modules.Indexing.Abstractions;
using Microsoft.Extensions.Options;

namespace LocalMind.Infrastructure.Indexing;

public sealed partial class TextChunker(IOptions<IndexingWorkerOptions> options) : ITextChunker
{
    public IReadOnlyList<DocumentChunkDraft> Chunk(IReadOnlyList<ExtractedDocumentSegment> segments)
    {
        ArgumentNullException.ThrowIfNull(segments);

        var chunkSize = Math.Max(options.Value.ChunkSizeCharacters, 1);
        var overlap = Math.Clamp(options.Value.ChunkOverlapCharacters, 0, chunkSize - 1);
        var previewLength = Math.Max(options.Value.TextPreviewLength, 1);
        var step = Math.Max(chunkSize - overlap, 1);
        var chunks = new List<DocumentChunkDraft>();
        var chunkIndex = 0;
        var documentCharPosition = 0;

        foreach (var segment in segments)
        {
            var normalized = NormalizeWhitespace(segment.Text);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                continue;
            }

            for (var start = 0; start < normalized.Length; start += step)
            {
                var length = Math.Min(chunkSize, normalized.Length - start);
                var content = normalized.Substring(start, length).Trim();
                if (string.IsNullOrWhiteSpace(content))
                {
                    continue;
                }

                var charStart = documentCharPosition + start;
                var charEnd = charStart + content.Length;
                chunks.Add(new DocumentChunkDraft(
                    chunkIndex++,
                    content,
                    BuildPreview(content, previewLength),
                    segment.PageNumber,
                    segment.SectionTitle,
                    CountTokens(content),
                    charStart,
                    charEnd));

                if (start + length >= normalized.Length)
                {
                    break;
                }
            }

            documentCharPosition += normalized.Length + 2;
        }

        return chunks;
    }

    private static string NormalizeWhitespace(string value)
    {
        return WhitespaceRegex().Replace(value.Trim(), " ");
    }

    private static string BuildPreview(string value, int previewLength)
    {
        return value.Length <= previewLength
            ? value
            : value[..previewLength].TrimEnd() + "...";
    }

    private static int CountTokens(string value)
    {
        return value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length;
    }

    [GeneratedRegex("\\s+")]
    private static partial Regex WhitespaceRegex();
}