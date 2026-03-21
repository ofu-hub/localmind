using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using LocalMind.Infrastructure.Persistence;

namespace LocalMind.Infrastructure.DesignTime;

public sealed class LocalMindDbContextFactory : IDesignTimeDbContextFactory<LocalMindDbContext>
{
    public LocalMindDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<LocalMindDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=localmind;Username=localmind;Password=localmind");
        return new LocalMindDbContext(optionsBuilder.Options);
    }
}
