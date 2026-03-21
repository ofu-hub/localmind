namespace LocalMind.Modules.AIProviders.Abstractions;

public sealed record ChatCompletionRequest(IReadOnlyList<ChatPromptMessage> Messages);
