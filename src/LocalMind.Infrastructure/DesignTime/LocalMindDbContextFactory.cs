using LocalMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LocalMind.Infrastructure.DesignTime;

public sealed class LocalMindDbContextFactory : IDesignTimeDbContextFactory<LocalMindDbContext>
{
    public LocalMindDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
            ?? Environment.GetEnvironmentVariable("CONNECTIONSTRINGS__POSTGRES")
            ?? "Host=localhost;Port=5432;Database=localmind;Username=localmind;Password=localmind";

        var optionsBuilder = new DbContextOptionsBuilder<LocalMindDbContext>();
        optionsBuilder.UseNpgsql(connectionString);
        return new LocalMindDbContext(optionsBuilder.Options);
    }
}