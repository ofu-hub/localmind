using LocalMind.Modules.Documents.Domain;
using LocalMind.Modules.Indexing.Domain;
using Microsoft.EntityFrameworkCore;

namespace LocalMind.Infrastructure.Persistence;

public sealed class LocalMindDbContext(DbContextOptions<LocalMindDbContext> options) : DbContext(options)
{
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();
    public DbSet<IndexingJob> IndexingJobs => Set<IndexingJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LocalMindDbContext).Assembly);
    }
}