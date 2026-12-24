namespace Corevia.Kit.DatabaseConnection.Abstractions;

/// <summary>
/// Resolved connection coordinates for a single database engine. All fields are
/// optional at this level; each provider's connection-string builder validates
/// the fields it actually requires.
/// </summary>
public sealed class DatabaseConnectionSettings
{
    public string? Host { get; set; }
    public string? Port { get; set; }
    public string? Database { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
}
