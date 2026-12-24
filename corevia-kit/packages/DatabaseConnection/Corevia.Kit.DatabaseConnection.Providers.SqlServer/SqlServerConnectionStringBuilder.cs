using Corevia.Kit.DatabaseConnection.Abstractions;

namespace Corevia.Kit.DatabaseConnection.Providers.SqlServer;

/// <summary>
/// Builds a SQL Server connection string from <see cref="DatabaseConnectionSettings"/>.
/// This is a direct port of the retired <c>SqlServerConnection.SqlServerConnectionStringFactory.Build</c>
/// helper from <c>corevia-market/shared/SqlServerConnection</c>: same named-instance handling,
/// the same Integrated-Security fallback when no username/password is supplied, and the same
/// "username without password" validation failure.
/// </summary>
public static class SqlServerConnectionStringBuilder
{
    public static string Build(DatabaseConnectionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.Host);
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.Database);

        var normalizedHost = settings.Host.Trim().Replace('/', '\\');
        var server = normalizedHost.Contains('\\', StringComparison.Ordinal)
            ? normalizedHost
            : string.IsNullOrWhiteSpace(settings.Port)
                ? normalizedHost
                : $"{normalizedHost},{settings.Port.Trim()}";

        var hasPassword = !string.IsNullOrWhiteSpace(settings.Password);
        var resolvedUser = string.IsNullOrWhiteSpace(settings.Username) && hasPassword ? "sa" : settings.Username;
        var hasUser = !string.IsNullOrWhiteSpace(resolvedUser);
        if (hasUser && !hasPassword)
        {
            throw new InvalidOperationException(
                "SQL Server credentials are incomplete. Set a password for the configured SQL Server username, " +
                "or leave both username and password empty to use Integrated Security.");
        }

        return hasUser
            ? $"Server={server};Database={settings.Database.Trim()};User Id={resolvedUser!.Trim()};Password={settings.Password};TrustServerCertificate=True;"
            : $"Server={server};Database={settings.Database.Trim()};Integrated Security=True;TrustServerCertificate=True;";
    }
}
