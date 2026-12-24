using System.Data.Common;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace DidarSyncService.Infrastructure.Resilience;

internal static class DatabaseConnectivityGuard
{
    public static bool IsDatabaseUnavailable(Exception exception)
    {
        var current = exception;
        while (current is not null)
        {
            if (current is DbException or TimeoutException or SqlException or NpgsqlException)
            {
                return true;
            }

            current = current.InnerException;
        }

        return false;
    }
}
