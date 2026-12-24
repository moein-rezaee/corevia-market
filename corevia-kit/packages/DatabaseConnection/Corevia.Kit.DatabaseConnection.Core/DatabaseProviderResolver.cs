using Corevia.Kit.DatabaseConnection.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Corevia.Kit.DatabaseConnection.Core;

internal static class DatabaseProviderResolver
{
    public static (DatabaseProviderKind Provider, string RawValue, string Source) Resolve(
        IConfiguration configuration,
        CoreviaDatabaseOptions options)
    {
        foreach (var key in options.ProviderConfigKeys)
        {
            var value = configuration[key];
            if (!string.IsNullOrWhiteSpace(value))
            {
                return (ParseProvider(value, options.DefaultProvider), value, $"config key '{key}'");
            }
        }

        return (options.DefaultProvider, options.DefaultProvider.ToString(), "default provider (no config key set)");
    }

    private static DatabaseProviderKind ParseProvider(string raw, DatabaseProviderKind fallback)
    {
        var normalized = raw.Trim();

        if (normalized.Equals("SqlServer", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("Sql", StringComparison.OrdinalIgnoreCase) ||
            normalized.Contains("sqlserver", StringComparison.OrdinalIgnoreCase))
        {
            return DatabaseProviderKind.SqlServer;
        }

        if (normalized.Equals("Postgres", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("PostgreSql", StringComparison.OrdinalIgnoreCase) ||
            normalized.Contains("postgres", StringComparison.OrdinalIgnoreCase))
        {
            return DatabaseProviderKind.Postgres;
        }

        return fallback;
    }
}
