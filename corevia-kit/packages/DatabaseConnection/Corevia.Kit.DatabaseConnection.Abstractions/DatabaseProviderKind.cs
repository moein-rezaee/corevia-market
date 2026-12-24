namespace Corevia.Kit.DatabaseConnection.Abstractions;

/// <summary>
/// The SQL engines this package knows how to build a connection string for and
/// select an EF Core provider for. Scope is deliberately limited to Postgres and
/// SQL Server - see the package overview spec for the rationale.
/// </summary>
public enum DatabaseProviderKind
{
    Postgres,
    SqlServer
}
