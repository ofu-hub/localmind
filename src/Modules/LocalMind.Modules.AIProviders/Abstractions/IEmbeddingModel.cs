namespace LocalMind.Modules.AIProviders.Abstractions;

public interface IEmbeddingModel
{
    Task<IReadOnlyList<float[]>> GenerateAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken);
}
