[فارسی](./README.fa.md)

# Corevia Kit DatabaseConnection

## Purpose
Provides connection-string building and EF Core provider selection for a "own storage"
service's two supported SQL engines: Postgres and SQL Server. A single registration entry
point, `AddCoreviaDatabase<TContext>`, resolves the configured provider and wires the
matching EF Core provider so the calling service never branches on engine itself.

## Replaces
This package is the Kit-First destination for two pieces of hand-rolled duplication found in
`corevia-market`:
- `shared/SqlServerConnection` (`SqlServerConnectionStringFactory.Build(host, port, database, user, password)`),
  previously duplicated via `ProjectReference` by `IdentityService.Infrastructure.SqlServer` and the
  `*.Infrastructure.SepidarDB` projects of `CustomerService`, `InvoiceService`, `CatalogService`, `OrderService`.
- The unvalidated inline Postgres connection-string pattern
  (`$"Host={host};Port={port};Database={database};Username={username};Password={password}"`)
  duplicated by every Postgres-using service (`IdentityService.Infrastructure.Postgres`,
  `BasketService.Infrastructure.Postgres`, `DidarSyncService`, and others). `Providers.Postgres`
  adds the Host/Database validation that inline pattern never had.
- The "one `Infrastructure.Postgres` project + one `Infrastructure.SqlServer` project" pattern
  itself: `AddCoreviaDatabase<TContext>` also absorbs EF-provider selection
  (`UseNpgsql`/`UseSqlServer`), so a Port-2 ("own storage") service collapses to a single
  `*.Infrastructure.Database` project instead of two parallel provider projects.

This package knows nothing about Sepidar, ERPs, or any vendor; it is a pure
connection-string-building and EF-provider-selection utility for the two SQL engines in use
across Market.

## Scope
This README covers package selection, configuration, registration, failure behavior, and
compatibility for this area.

## Packages
- `Corevia.Kit.DatabaseConnection.Abstractions` v1.0.0
- `Corevia.Kit.DatabaseConnection.Core` v1.0.0
- `Corevia.Kit.DatabaseConnection.Providers.Postgres` v1.0.0
- `Corevia.Kit.DatabaseConnection.Providers.SqlServer` v1.0.0

## Prerequisites
- Reference `Corevia.Kit.DatabaseConnection.Core` (it transitively brings in both providers).
- Supply runtime configuration (and secrets, through the consuming application) for the
  selected engine's host/port/database/username/password.

## Configuration
`AddCoreviaDatabase<TContext>(configuration)` reads a provider-selection key (`DatabaseProvider`
by default) whose value is `Postgres` or `SqlServer` (case-insensitive; `Sql`/`PostgreSql` are
also accepted). Pass a `configureOptions` callback to `AddCoreviaDatabase` to override:
- `ProviderConfigKeys` / `DefaultProvider` - which config keys/env vars select the engine and
  what to default to when none are set.
- `Postgres` / `SqlServer` (`DatabaseConnectionSettingsResolverOptions`) - the ordered
  config-key fallbacks and defaults used to resolve `Host`/`Port`/`Database`/`Username`/`Password`
  for each engine. This is how an existing service (for example IdentityService, which keeps
  `IdentityDb:Provider` / `DB_PROVIDER` and its historical `POSTGRES_*` / `SQLSERVER_*` keys)
  preserves its exact existing configuration contract instead of being forced onto new key names.
- `CommandTimeoutSeconds` (SQL Server only) and `EnableRetryOnFailure` (both engines).

## Run / Usage
Registration entry point:
- `AddCoreviaDatabase<TContext>(IConfiguration, Action<CoreviaDatabaseOptions>? = null)`

Lower-level building blocks are available if a consumer needs them directly:
- `PostgresConnectionStringBuilder.Build` / `DbContextOptionsBuilder.UseCoreviaPostgres`
- `SqlServerConnectionStringBuilder.Build` / `DbContextOptionsBuilder.UseCoreviaSqlServer`

## Failure Behavior
- Postgres: a missing or blank `Host` or `Database` throws `InvalidOperationException` before
  any connection is attempted.
- SQL Server: a configured username without a password throws `InvalidOperationException`
  (preserving `SqlServerConnectionStringFactory`'s original Integrated-Security-fallback
  validation); leaving both username and password empty falls back to Integrated Security.

## Compatibility
New package; no prior public namespace to preserve compatibility with.

## Validation / Verification
- Build the package traversal with `dotnet build Corevia.Kit.packages.proj`.
- Validate documentation with `ruby .gitlab/ci/validate.rb documentation`.

## Troubleshooting
Confirm the resolved provider (see the `[Corevia.Kit.DatabaseConnection]` console line emitted
at registration time), the configuration section, and that the required Host/Database values
are present before changing consumer code.

## Specs
- [Overview](./docs/specs/overview.md)
- [Contracts](./docs/specs/contracts.md)
- [Acceptance](./docs/specs/acceptance.md)
- [Changelog](./docs/specs/changelog.md)

## Change Log
- 2026-10-04: Initial implementation of `Corevia.Kit.DatabaseConnection.{Abstractions,Core,Providers.Postgres,Providers.SqlServer}`, resolving the Pending Decision recorded in `docs/specs/market-shared-documentation-migration-audit.md`.

## Ownership
- Platform Engineering
