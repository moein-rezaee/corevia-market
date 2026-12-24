namespace Corevia.Kit.DatabaseConnection.Abstractions;

/// <summary>
/// Describes how to resolve one engine's <see cref="DatabaseConnectionSettings"/> from
/// <c>IConfiguration</c>: for each field, an ordered list of configuration keys to probe
/// (first non-blank value wins) plus a fallback default. This lets each consuming service
/// keep its own historical environment-variable / config-key names and defaults instead of
/// being forced onto a single hardcoded naming convention.
/// </summary>
public sealed class DatabaseConnectionSettingsResolverOptions
{
    public IReadOnlyList<string> HostKeys { get; set; } = Array.Empty<string>();
    public string? HostDefault { get; set; }

    public IReadOnlyList<string> PortKeys { get; set; } = Array.Empty<string>();
    public string? PortDefault { get; set; }

    public IReadOnlyList<string> DatabaseKeys { get; set; } = Array.Empty<string>();
    public string? DatabaseDefault { get; set; }

    public IReadOnlyList<string> UsernameKeys { get; set; } = Array.Empty<string>();
    public string? UsernameDefault { get; set; }

    public IReadOnlyList<string> PasswordKeys { get; set; } = Array.Empty<string>();
    public string? PasswordDefault { get; set; }
}
