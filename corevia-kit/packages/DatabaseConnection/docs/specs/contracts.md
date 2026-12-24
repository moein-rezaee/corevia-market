[فارسی](./contracts.fa.md)

# DatabaseConnection Contracts Spec

## Public API
- `DatabaseProviderKind` (`Postgres`, `SqlServer`)
- `DatabaseConnectionSettings` (`Host`, `Port`, `Database`, `Username`, `Password`)
- `DatabaseConnectionSettingsResolverOptions` (per-field ordered config-key fallbacks + defaults)
- `CoreviaDatabaseOptions` (`ProviderConfigKeys`, `DefaultProvider`, `Postgres`, `SqlServer`, `CommandTimeoutSeconds`, `EnableRetryOnFailure`)
- `AddCoreviaDatabase<TContext>(this IServiceCollection, IConfiguration, Action<CoreviaDatabaseOptions>? = null)` - the single registration entry point
- `PostgresConnectionStringBuilder.Build(DatabaseConnectionSettings)`
- `DbContextOptionsBuilder.UseCoreviaPostgres(DatabaseConnectionSettings, string migrationsAssemblyName, bool enableRetryOnFailure = true)`
- `SqlServerConnectionStringBuilder.Build(DatabaseConnectionSettings)`
- `DbContextOptionsBuilder.UseCoreviaSqlServer(DatabaseConnectionSettings, int commandTimeoutSeconds = 30, bool enableRetryOnFailure = true)`

## Configuration Contract
- Provider selection: the first non-blank value among `CoreviaDatabaseOptions.ProviderConfigKeys` (default: `["DatabaseProvider"]`) selects the engine; accepted values are case-insensitive and include `Postgres`/`PostgreSql` and `SqlServer`/`Sql`. When none resolve, `CoreviaDatabaseOptions.DefaultProvider` (default: `Postgres`) is used.
- Connection settings: for each of `Host`/`Port`/`Database`/`Username`/`Password`, the first non-blank value among the corresponding `*Keys` list in `CoreviaDatabaseOptions.Postgres`/`SqlServer` wins; otherwise the corresponding `*Default` is used.
- A consuming service overrides `ProviderConfigKeys`, `DefaultProvider`, `Postgres`, and `SqlServer` via the `configureOptions` callback to preserve its own historical configuration-key names and defaults (for example IdentityService keeps `IdentityDb:Provider` / `DB_PROVIDER` and its `POSTGRES_*` / `SQLSERVER_*` keys).

## Behavioral Contract
- `AddCoreviaDatabase<TContext>` registers exactly one `DbContext` configuration for `TContext`, using the resolved provider's connection string and EF Core provider. The non-selected engine's provider package types are never constructed and no connection to it is ever attempted.
- The migrations assembly used for Postgres is always `typeof(TContext).Assembly.GetName().Name`, so migrations live alongside the consuming service's single merged Infrastructure/Database project.
- `EnableRetryOnFailure` (default `true`) enables each EF Core provider's own transient-failure retry policy; SQL Server additionally applies `CommandTimeoutSeconds` (default `30`).
- A `[Corevia.Kit.DatabaseConnection]` line is written to the console at registration time, stating the resolved provider, its raw configuration value, and which configuration key (or the default) produced it.

## Failure Contract
- `PostgresConnectionStringBuilder.Build` throws `InvalidOperationException` when `Host` or `Database` is missing or blank.
- `SqlServerConnectionStringBuilder.Build` throws `ArgumentException` when `Host` or `Database` is missing or blank, and `InvalidOperationException` when a username is configured without a password (Integrated Security is used only when both are empty).

## Compatibility Contract
New package area; no prior public namespace to preserve compatibility with.

## Last Updated
- 2026-10-04
