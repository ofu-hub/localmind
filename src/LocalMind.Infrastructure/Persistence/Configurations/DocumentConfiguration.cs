using LocalMind.Modules.Documents.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalMind.Infrastructure.Persistence.Configurations;

public sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("Documents");

        builder.HasKey(document => document.Id);
        builder.Property(document => document.OriginalFileName).HasMaxLength(512).IsRequired();
        builder.Property(document => document.StoredFileName).HasMaxLength(256).IsRequired();
        builder.Property(document => document.ContentType).HasMaxLength(256).IsRequired();
        builder.Property(document => document.StoragePath).HasMaxLength(1024).IsRequired();
        builder.Property(document => document.Checksum).HasMaxLength(128).IsRequired();
        builder.Property(document => document.Status).HasConversion<string>().HasMaxLength(64).IsRequired();
        builder.Property(document => document.FailureReason).HasMaxLength(2048);
        builder.Property(document => document.SizeBytes).IsRequired();
        builder.Property(document => document.CreatedAtUtc).IsRequired();
        builder.Property(document => document.UpdatedAtUtc).IsRequired();

        builder.HasIndex(document => document.Status);
        builder.HasIndex(document => document.CreatedAtUtc);
    }
}
