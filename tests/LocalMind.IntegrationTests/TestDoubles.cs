using LocalMind.Modules.AIProviders.Abstractions;
using LocalMind.Modules.Search.Abstractions;
using LocalMind.Modules.Settings.Abstractions;
using LocalMind.Modules.Settings.Application;

namespace LocalMind.IntegrationTests;

internal sealed class FakeEmbeddingModel : IEmbeddingModel
{
    public Task<IReadOnlyList<float[]>> GenerateAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken)
    {
        var vectors = inputs.Select(CreateEmbeddingVector).ToArray();
        return Task.FromResult<IReadOnlyList<float[]>>(vectors);
    }

    internal static float[] CreateEmbeddingVector(string input)
    {
        var vector = new float[27];
        foreach (var character in input.ToLowerInvariant())
        {
            if (character is >= 'a' and <= 'z')
            {
                vector[character - 'a'] += 1;
            }
        }

        vector[26] = input.Length;
        return vector;
    }
}

internal sealed class RecordingEmbeddingModel : IEmbeddingModel
{
    public List<int> BatchSizes { get; } = [];
    public List<int> BatchCharacterCounts { get; } = [];

    public Task<IReadOnlyList<float[]>> GenerateAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken)
    {
        BatchSizes.Add(inputs.Count);
        BatchCharacterCounts.Add(inputs.Sum(static input => input.Length));
        var vectors = inputs.Select(FakeEmbeddingModel.CreateEmbeddingVector).ToArray();
        return Task.FromResult<IReadOnlyList<float[]>>(vectors);
    }
}

internal sealed class FakeChatModel : IChatModel
{
    public Task<ChatCompletionResult> GenerateAsync(ChatCompletionRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ChatCompletionResult("The launch code phrase is orbital pineapple ledger.", "fake-chat", "fake-model"));
    }
}

internal sealed class InMemoryVectorStore : IVectorStore
{
    private readonly List<VectorizedDocumentChunk> _chunks = [];

    public Task UpsertAsync(IReadOnlyList<VectorizedDocumentChunk> chunks, CancellationToken cancellationToken)
    {
        foreach (var chunk in chunks)
        {
            _chunks.RemoveAll(existing => existing.ChunkId == chunk.ChunkId);
            _chunks.Add(chunk);
        }

        return Task.CompletedTask;
    }

    public Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken)
    {
        _chunks.RemoveAll(chunk => chunk.DocumentId == documentId);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SemanticSearchMatch>> SearchAsync(float[] vector, int limit, IReadOnlyCollection<Guid>? documentIds, CancellationToken cancellationToken)
    {
        var filtered = documentIds is { Count: > 0 }
            ? _chunks.Where(chunk => documentIds.Contains(chunk.DocumentId))
            : _chunks.AsEnumerable();

        var matches = filtered
            .Select(chunk => new SemanticSearchMatch(
                chunk.ChunkId,
                chunk.DocumentId,
                chunk.FileName,
                chunk.ChunkIndex,
                chunk.Content,
                chunk.TextPreview,
                CosineSimilarity(vector, chunk.Vector),
                chunk.PageNumber,
                chunk.SectionTitle,
                chunk.TokenCount,
                chunk.CharStart,
                chunk.CharEnd))
            .OrderByDescending(match => match.Score)
            .Take(limit)
            .ToArray();

        return Task.FromResult<IReadOnlyList<SemanticSearchMatch>>(matches);
    }

    private static double CosineSimilarity(float[] left, float[] right)
    {
        double dot = 0;
        double leftNorm = 0;
        double rightNorm = 0;

        for (var index = 0; index < left.Length; index++)
        {
            dot += left[index] * right[index];
            leftNorm += left[index] * left[index];
            rightNorm += right[index] * right[index];
        }

        if (leftNorm == 0 || rightNorm == 0)
        {
            return 0;
        }

        return dot / (Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm));
    }
}

internal sealed class FakeAiDefaultsProvider : IAiDefaultsProvider
{
    public AiSettingsSnapshot GetDefaults()
    {
        return new AiSettingsSnapshot("ollama", "qwen2.5:7b-instruct", "ollama", "nomic-embed-text");
    }
}

internal sealed class InMemoryDocumentVectorCleanup(IVectorStore vectorStore) : LocalMind.Modules.Documents.Abstractions.IDocumentVectorCleanup
{
    public Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken cancellationToken)
    {
        return vectorStore.DeleteByDocumentIdAsync(documentId, cancellationToken);
    }
}