using Corevia.Kit.DatabaseConnection.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Corevia.Kit.DatabaseConnection.Providers.SqlServer;

/// <summary>
/// EF Core provider registration extension for SQL Server (<c>UseSqlServer</c>).
/// </summary>
public static class SqlServerDbContextOptionsExtensions
{
    public static DbContextOptionsBuilder UseCoreviaSqlServer(
        this DbContextOptionsBuilder optionsBuilder,
        DatabaseConnectionSettings settings,
        int commandTimeoutSeconds = 30,
        bool enableRetryOnFailure = true)
    {
        var connectionString = SqlServerConnectionStringBuilder.Build(settings);

        return optionsBuilder.UseSqlServer(connectionString, sqlServer =>
        {
            sqlServer.CommandTimeout(commandTimeoutSeconds);
            if (enableRetryOnFailure)
            {
                sqlServer.EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null);
            }
        });
    }
}
