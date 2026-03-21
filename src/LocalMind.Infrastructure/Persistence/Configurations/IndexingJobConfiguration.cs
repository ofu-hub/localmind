using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LocalMind.Infrastructure.Persistence.Configurations;

public sealed class IndexingJobConfiguration : IEntityTypeConfiguration<IndexingJob>
{
    public void Configure(EntityTypeBuilder<IndexingJob> builder)
    {
        builder.ToTable("IndexingJobs");

        builder.HasKey(indexingJob => indexingJob.Id);
        builder.Property(indexingJob => indexingJob.Status).HasConversion<string>().HasMaxLength(64).IsRequired();
        builder.Property(indexingJob => indexingJob.CurrentStage).HasConversion<string>().HasMaxLength(64).IsRequired();
        builder.Property(indexingJob => indexingJob.ErrorCode).HasMaxLength(128);
        builder.Property(indexingJob => indexingJob.ErrorMessage).HasMaxLength(2048);
        builder.Property(indexingJob => indexingJob.AttemptCount).IsRequired();
        builder.Property(indexingJob => indexingJob.CreatedAtUtc).IsRequired();

        builder.HasOne<Document>()
            .WithMany()
            .HasForeignKey(indexingJob => indexingJob.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(indexingJob => new { indexingJob.DocumentId, indexingJob.CreatedAtUtc });
        builder.HasIndex(indexingJob => indexingJob.Status);
        builder.HasIndex(indexingJob => indexingJob.CurrentStage);
    }
}