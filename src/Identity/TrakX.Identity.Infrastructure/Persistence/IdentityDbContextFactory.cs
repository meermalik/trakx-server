using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TrakX.Identity.Infrastructure.Persistence;

/// <summary>Used only by `dotnet ef`, so tooling never boots the web host (which could apply migrations).</summary>
public sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Identity")
            ?? "Host=localhost;Database=trakx;Username=trakx;Password=unused-at-design-time";

        var builder = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", IdentityDbContext.Schema));
        builder.UseOpenIddict<Guid>();
        return new IdentityDbContext(builder.Options);
    }
}
