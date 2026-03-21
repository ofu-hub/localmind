namespace LocalMind.Modules.Chat.Domain;

public sealed class ChatSession
{
    private ChatSession()
    {
    }

    private ChatSession(Guid id, DateTimeOffset createdAtUtc)
    {
        Id = id;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static ChatSession Create(Guid id, DateTimeOffset createdAtUtc)
    {
        return new ChatSession(id, createdAtUtc);
    }

    public void Touch(DateTimeOffset updatedAtUtc)
    {
        UpdatedAtUtc = updatedAtUtc;
    }
}
