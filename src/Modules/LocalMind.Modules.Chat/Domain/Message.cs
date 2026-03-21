namespace LocalMind.Modules.Chat.Domain;

public sealed class Message
{
    private Message()
    {
    }

    private Message(
        Guid id,
        Guid chatSessionId,
        MessageRole role,
        string content,
        string? citationsJson,
        string? provider,
        string? model,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        ChatSessionId = chatSessionId;
        Role = role;
        Content = content;
        CitationsJson = citationsJson;
        Provider = provider;
        Model = model;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid ChatSessionId { get; private set; }
    public MessageRole Role { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public string? CitationsJson { get; private set; }
    public string? Provider { get; private set; }
    public string? Model { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Message CreateUser(Guid id, Guid chatSessionId, string content, DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        return new Message(id, chatSessionId, MessageRole.User, content.Trim(), null, null, null, createdAtUtc);
    }

    public static Message CreateAssistant(
        Guid id,
        Guid chatSessionId,
        string content,
        string? citationsJson,
        string provider,
        string model,
        DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);

        return new Message(id, chatSessionId, MessageRole.Assistant, content.Trim(), citationsJson, provider, model, createdAtUtc);
    }
}
