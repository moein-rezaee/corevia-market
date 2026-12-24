using Corevia.Kit.DatabaseConnection.Abstractions;

namespace Corevia.Kit.DatabaseConnection.Providers.Postgres;

/// <summary>
/// Builds an Npgsql connection string from <see cref="DatabaseConnectionSettings"/>.
/// This ports the inline <c>$"Host={host};Port={port};Database={database};Username={username};Password={password}"</c>
/// pattern duplicated across every Postgres-using Market service (see the DatabaseConnection
/// package overview spec), adding the validation that inline pattern never had: a missing or
/// blank Host or Database now fails fast instead of producing a broken connection string.
/// </summary>
public static class PostgresConnectionStringBuilder
{
    public static string Build(DatabaseConnectionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            throw new InvalidOperationException(
                "Postgres connection settings are incomplete: 'Host' is required.");
        }

        if (string.IsNullOrWhiteSpace(settings.Database))
        {
            throw new InvalidOperationException(
                "Postgres connection settings are incomplete: 'Database' is required.");
        }

        var connectionString = $"Host={settings.Host.Trim()};";

        if (!string.IsNullOrWhiteSpace(settings.Port))
        {
            connectionString += $"Port={settings.Port.Trim()};";
        }

        connectionString += $"Database={settings.Database.Trim()};";

        if (!string.IsNullOrWhiteSpace(settings.Username))
        {
            connectionString += $"Username={settings.Username.Trim()};";
        }

        if (!string.IsNullOrWhiteSpace(settings.Password))
        {
            connectionString += $"Password={settings.Password};";
        }

        return connectionString;
    }
}
