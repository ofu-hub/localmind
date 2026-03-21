using LocalMind.Modules.Settings.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalMind.Infrastructure.Persistence.Configurations;

public sealed class AiSettingsConfiguration : IEntityTypeConfiguration<AiSettings>
{
    public void Configure(EntityTypeBuilder<AiSettings> builder)
    {
        builder.ToTable("AiSettings");

        builder.HasKey(settings => settings.Id);
        builder.Property(settings => settings.ChatProvider).HasMaxLength(128).IsRequired();
        builder.Property(settings => settings.ChatModel).HasMaxLength(256).IsRequired();
        builder.Property(settings => settings.EmbeddingProvider).HasMaxLength(128).IsRequired();
        builder.Property(settings => settings.EmbeddingModel).HasMaxLength(256).IsRequired();
        builder.Property(settings => settings.CreatedAtUtc).IsRequired();
        builder.Property(settings => settings.UpdatedAtUtc).IsRequired();
    }
}
