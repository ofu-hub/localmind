using LocalMind.Modules.Documents.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalMind.Infrastructure.Persistence.Configurations;

public sealed class DocumentChunkConfiguration : IEntityTypeConfiguration<DocumentChunk>
{
    public void Configure(EntityTypeBuilder<DocumentChunk> builder)
    {
        builder.ToTable("DocumentChunks");

        builder.HasKey(documentChunk => documentChunk.Id);
        builder.Property(documentChunk => documentChunk.TextPreview).HasMaxLength(1024).IsRequired();
        builder.Property(documentChunk => documentChunk.SectionTitle).HasMaxLength(512);
        builder.Property(documentChunk => documentChunk.VectorId).HasMaxLength(256);
        builder.Property(documentChunk => documentChunk.TokenCount).IsRequired();
        builder.Property(documentChunk => documentChunk.CharStart).IsRequired();
        builder.Property(documentChunk => documentChunk.CharEnd).IsRequired();
        builder.Property(documentChunk => documentChunk.CreatedAtUtc).IsRequired();

        builder.HasOne<Document>()
            .WithMany()
            .HasForeignKey(documentChunk => documentChunk.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(documentChunk => new { documentChunk.DocumentId, documentChunk.ChunkIndex }).IsUnique();
        builder.HasIndex(documentChunk => documentChunk.PageNumber);
    }
}