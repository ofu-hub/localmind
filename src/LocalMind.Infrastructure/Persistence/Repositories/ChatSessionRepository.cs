using LocalMind.Modules.Chat.Abstractions;
using LocalMind.Modules.Chat.Domain;
using Microsoft.EntityFrameworkCore;

namespace LocalMind.Infrastructure.Persistence.Repositories;

public sealed class ChatSessionRepository(LocalMindDbContext dbContext) : IChatSessionRepository
{
    public Task AddAsync(ChatSession chatSession, CancellationToken cancellationToken)
    {
        return dbContext.ChatSessions.AddAsync(chatSession, cancellationToken).AsTask();
    }

    public Task<ChatSession?> GetByIdAsync(Guid chatSessionId, CancellationToken cancellationToken)
    {
        return dbContext.ChatSessions.SingleOrDefaultAsync(chatSession => chatSession.Id == chatSessionId, cancellationToken);
    }
}
