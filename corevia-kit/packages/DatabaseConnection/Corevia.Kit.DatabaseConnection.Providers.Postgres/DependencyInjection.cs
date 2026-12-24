using Corevia.Kit.DatabaseConnection.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Corevia.Kit.DatabaseConnection.Providers.Postgres;

/// <summary>
/// EF Core provider registration extension for Postgres (<c>UseNpgsql</c>).
/// </summary>
public static class PostgresDbContextOptionsExtensions
{
    public static DbContextOptionsBuilder UseCoreviaPostgres(
        this DbContextOptionsBuilder optionsBuilder,
        DatabaseConnectionSettings settings,
        string migrationsAssemblyName,
        bool enableRetryOnFailure = true)
    {
        var connectionString = PostgresConnectionStringBuilder.Build(settings);

        return optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsAssembly(migrationsAssemblyName);
            if (enableRetryOnFailure)
            {
                npgsql.EnableRetryOnFailure();
            }
        });
    }
}
