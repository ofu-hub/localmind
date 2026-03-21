namespace LocalMind.Modules.AIProviders.Abstractions;

public interface IChatModel
{
    Task<ChatCompletionResult> GenerateAsync(ChatCompletionRequest request, CancellationToken cancellationToken);
}
