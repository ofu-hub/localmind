namespace LocalMind.Modules.Indexing.Abstractions;

public sealed record ExtractedDocumentSegment(string Text, int? PageNumber, string? SectionTitle);