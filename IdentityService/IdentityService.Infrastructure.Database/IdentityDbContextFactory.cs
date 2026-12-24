using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace IdentityService.Infrastructure.Database;

public sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        static string? ResolveEnv(params string[] keys)
            => keys.Select(Environment.GetEnvironmentVariable)
                .FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

        var host = ResolveEnv("POSTGRES_HOST") ?? "localhost";
        var port = ResolveEnv("POSTGRES_PORT") ?? "5432";
        var database = ResolveEnv("IDENTITY_POSTGRES_DB", "POSTGRES_DB") ?? "identitydb";
        var username = ResolveEnv("POSTGRES_USER") ?? "postgres";
        var password = ResolveEnv("POSTGRES_PASSWORD") ?? "postgres";

        var connectionString = $"Host={host};Port={port};Database={database};Username={username};Password={password}";

        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure())
            .Options;

        return new IdentityDbContext(options);
    }
}
