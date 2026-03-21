namespace LocalMind.Modules.AIProviders.Abstractions;

public sealed record ChatCompletionResult(string Content, string Provider, string Model);
