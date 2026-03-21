using System.Text;
using LocalMind.Modules.Indexing.Abstractions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace LocalMind.Infrastructure.Indexing;

public sealed class DocumentContentExtractor : IDocumentContentExtractor
{
    public async Task<IReadOnlyList<ExtractedDocumentSegment>> ExtractAsync(string fileName, Stream content, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(content);

        if (content.CanSeek)
        {
            content.Position = 0;
        }

        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".txt" => await ExtractTextAsync(content, cancellationToken),
            ".md" => await ExtractMarkdownAsync(content, cancellationToken),
            ".pdf" => ExtractPdf(content),
            var extension => throw new NotSupportedException($"Extraction is not supported for '{extension}'.")
        };
    }

    private static async Task<IReadOnlyList<ExtractedDocumentSegment>> ExtractTextAsync(Stream content, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var text = await reader.ReadToEndAsync(cancellationToken);
        return CreateFallbackSegment(text);
    }

    private static async Task<IReadOnlyList<ExtractedDocumentSegment>> ExtractMarkdownAsync(Stream content, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var text = await reader.ReadToEndAsync(cancellationToken);
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var segments = new List<ExtractedDocumentSegment>();
        var currentHeading = default(string);
        var builder = new StringBuilder();

        foreach (var rawLine in lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var line = rawLine.TrimEnd();

            if (line.StartsWith('#'))
            {
                FlushMarkdownSegment(segments, builder, currentHeading);
                currentHeading = line.TrimStart('#', ' ').Trim();
                continue;
            }

            if (builder.Length > 0)
            {
                builder.AppendLine();
            }

            builder.Append(line);
        }

        FlushMarkdownSegment(segments, builder, currentHeading);
        return segments.Count > 0 ? segments : CreateFallbackSegment(text);
    }

    private static IReadOnlyList<ExtractedDocumentSegment> ExtractPdf(Stream content)
    {
        using var document = PdfDocument.Open(content);
        var segments = new List<ExtractedDocumentSegment>();

        foreach (var page in document.GetPages())
        {
            var text = ContentOrderTextExtractor.GetText(page).Trim();
            if (!string.IsNullOrWhiteSpace(text))
            {
                segments.Add(new ExtractedDocumentSegment(text, page.Number, null));
            }
        }

        return segments;
    }

    private static IReadOnlyList<ExtractedDocumentSegment> CreateFallbackSegment(string text)
    {
        var normalizedText = text.Trim();
        return string.IsNullOrWhiteSpace(normalizedText)
            ? []
            : [new ExtractedDocumentSegment(normalizedText, null, null)];
    }

    private static void FlushMarkdownSegment(List<ExtractedDocumentSegment> segments, StringBuilder builder, string? currentHeading)
    {
        var text = builder.ToString().Trim();
        if (!string.IsNullOrWhiteSpace(text))
        {
            segments.Add(new ExtractedDocumentSegment(text, null, string.IsNullOrWhiteSpace(currentHeading) ? null : currentHeading));
        }

        builder.Clear();
    }
}