namespace Corevia.Kit.DatabaseConnection.Abstractions;

/// <summary>
/// Options for the single <c>AddCoreviaDatabase&lt;TContext&gt;</c> registration entry point.
/// Generic defaults are provided so a new consumer can call the extension with no
/// configuration callback at all; a consumer migrating an existing service (such as
/// IdentityService) overrides <see cref="ProviderConfigKeys"/>, <see cref="Postgres"/> and
/// <see cref="SqlServer"/> to preserve its own historical config-key names and defaults.
/// </summary>
public sealed class CoreviaDatabaseOptions
{
    /// <summary>
    /// Ordered configuration keys probed to resolve the active provider. The first
    /// non-blank value wins. Accepted values (case-insensitive) include "Postgres",
    /// "PostgreSql", "SqlServer" and "Sql".
    /// </summary>
    public IReadOnlyList<string> ProviderConfigKeys { get; set; } = new[] { "DatabaseProvider" };

    /// <summary>
    /// Provider used when none of <see cref="ProviderConfigKeys"/> resolves to a value.
    /// </summary>
    public DatabaseProviderKind DefaultProvider { get; set; } = DatabaseProviderKind.Postgres;

    public DatabaseConnectionSettingsResolverOptions Postgres { get; set; } = new()
    {
        HostKeys = new[] { "Database:Postgres:Host" },
        HostDefault = "localhost",
        PortKeys = new[] { "Database:Postgres:Port" },
        PortDefault = "5432",
        DatabaseKeys = new[] { "Database:Postgres:Database" },
        UsernameKeys = new[] { "Database:Postgres:Username" },
        PasswordKeys = new[] { "Database:Postgres:Password" },
    };

    public DatabaseConnectionSettingsResolverOptions SqlServer { get; set; } = new()
    {
        HostKeys = new[] { "Database:SqlServer:Host" },
        HostDefault = "localhost",
        PortKeys = new[] { "Database:SqlServer:Port" },
        PortDefault = "1433",
        DatabaseKeys = new[] { "Database:SqlServer:Database" },
        UsernameKeys = new[] { "Database:SqlServer:Username" },
        PasswordKeys = new[] { "Database:SqlServer:Password" },
    };

    /// <summary>
    /// SQL Server command timeout in seconds (unused for Postgres). Matches the
    /// configurable <c>IdentityDb:CommandTimeoutSeconds</c> behavior ported from
    /// IdentityService.Infrastructure.SqlServer.
    /// </summary>
    public int CommandTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Whether to enable the EF Core provider's built-in transient-failure retry policy.
    /// Both ported providers enabled this unconditionally; exposed here as a toggle.
    /// </summary>
    public bool EnableRetryOnFailure { get; set; } = true;
}
