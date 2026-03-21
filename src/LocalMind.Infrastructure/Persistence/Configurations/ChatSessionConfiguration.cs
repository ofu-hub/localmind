using LocalMind.Modules.Chat.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalMind.Infrastructure.Persistence.Configurations;

public sealed class ChatSessionConfiguration : IEntityTypeConfiguration<ChatSession>
{
    public void Configure(EntityTypeBuilder<ChatSession> builder)
    {
        builder.ToTable("ChatSessions");

        builder.HasKey(chatSession => chatSession.Id);
        builder.Property(chatSession => chatSession.CreatedAtUtc).IsRequired();
        builder.Property(chatSession => chatSession.UpdatedAtUtc).IsRequired();
        builder.HasIndex(chatSession => chatSession.CreatedAtUtc);
    }
}
