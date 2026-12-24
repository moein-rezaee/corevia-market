namespace SqlServerConnection;

public static class SqlServerConnectionStringFactory
{
    public static string Build(
        string host,
        string? port,
        string database,
        string? user,
        string? password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(database);

        var normalizedHost = host.Trim().Replace('/', '\\');
        var server = normalizedHost.Contains('\\', StringComparison.Ordinal)
            ? normalizedHost
            : string.IsNullOrWhiteSpace(port)
                ? normalizedHost
                : $"{normalizedHost},{port.Trim()}";

        var hasPassword = !string.IsNullOrWhiteSpace(password);
        var resolvedUser = string.IsNullOrWhiteSpace(user) && hasPassword ? "sa" : user;
        var hasUser = !string.IsNullOrWhiteSpace(resolvedUser);
        if (hasUser && !hasPassword)
        {
            throw new InvalidOperationException(
                "SQL Server credentials are incomplete. Set SQLSERVER_PASSWORD for SQLSERVER_USER, or leave both empty to use Integrated Security.");
        }

        return hasUser
            ? $"Server={server};Database={database.Trim()};User Id={resolvedUser!.Trim()};Password={password};TrustServerCertificate=True;"
            : $"Server={server};Database={database.Trim()};Integrated Security=True;TrustServerCertificate=True;";
    }
}
