using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DidarSyncService.Infrastructure.Data;

public sealed class DidarSyncDesignTimeDbContextFactory : IDesignTimeDbContextFactory<DidarSyncDbContext>
{
    public DidarSyncDbContext CreateDbContext(string[] args)
    {
        var provider = (Environment.GetEnvironmentVariable("DIDARSYNC_DESIGN_TIME_PROVIDER")
            ?? Environment.GetEnvironmentVariable("DB_PROVIDER")
            ?? "postgres").Trim().ToLowerInvariant();

        var options = new DbContextOptionsBuilder<DidarSyncDbContext>();

        if (provider.Contains("sqlserver", StringComparison.Ordinal) || provider == "sql")
        {
            var connectionString = Environment.GetEnvironmentVariable("DIDARSYNC_DESIGN_TIME_CONNECTION")
                ?? "Server=localhost,1433;Database=didarsyncdb;User Id=sa;Password=REPLACE_ME;TrustServerCertificate=true;";

            options.UseSqlServer(connectionString);
        }
        else
        {
            var connectionString = Environment.GetEnvironmentVariable("DIDARSYNC_DESIGN_TIME_CONNECTION")
                ?? "Host=localhost;Port=5432;Database=didarsyncdb;Username=postgres;Password=REPLACE_ME";

            options.UseNpgsql(connectionString);
        }

        return new DidarSyncDbContext(options.Options);
    }
}
