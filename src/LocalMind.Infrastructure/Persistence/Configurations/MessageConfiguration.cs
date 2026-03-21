using LocalMind.Modules.Chat.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalMind.Infrastructure.Persistence.Configurations;

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("Messages");

        builder.HasKey(message => message.Id);
        builder.Property(message => message.Content).HasMaxLength(8192).IsRequired();
        builder.Property(message => message.CitationsJson).HasMaxLength(8192);
        builder.Property(message => message.Provider).HasMaxLength(128);
        builder.Property(message => message.Model).HasMaxLength(256);
        builder.Property(message => message.CreatedAtUtc).IsRequired();
        builder.Property(message => message.Role).HasConversion<string>().HasMaxLength(32).IsRequired();

        builder.HasOne<ChatSession>()
            .WithMany()
            .HasForeignKey(message => message.ChatSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(message => new { message.ChatSessionId, message.CreatedAtUtc });
    }
}
