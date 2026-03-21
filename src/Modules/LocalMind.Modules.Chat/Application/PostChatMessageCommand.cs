namespace LocalMind.Modules.Chat.Application;

public sealed record PostChatMessageCommand(string Content, int TopK = 5, IReadOnlyCollection<Guid>? DocumentIds = null);
