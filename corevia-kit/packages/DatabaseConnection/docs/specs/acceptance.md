[فارسی](./acceptance.fa.md)

# DatabaseConnection Acceptance Spec

## Package Boundary
- Abstractions do not reference Core or either `Providers.*` package.
- Core contains only the single registration entry point and engine/settings resolution glue; it project-references both `Providers.Postgres` and `Providers.SqlServer` so it can dispatch to either at registration time (a consumer never references the provider packages directly).
- Concrete connection-string building and the `UseNpgsql`/`UseSqlServer` EF Core registration extension live in `Providers.Postgres`/`Providers.SqlServer` respectively.

## Registration
- Given a configuration value that resolves to `Postgres` (or no provider-selection key set at all, using the default), `AddCoreviaDatabase<TContext>` registers `TContext` configured with `UseNpgsql` and never constructs a SQL Server connection.
- Given a configuration value that resolves to `SqlServer`, `AddCoreviaDatabase<TContext>` registers `TContext` configured with `UseSqlServer` and never constructs a Postgres connection.
- A consuming service can override every config-key name and default used for provider selection and for each engine's connection settings via the `configureOptions` callback, to preserve an existing service's historical configuration contract exactly.

## Runtime Behavior
- The Postgres migrations assembly is always resolved from `typeof(TContext).Assembly`, so migrations stay colocated with the consuming service's single merged Infrastructure/Database project (a service may keep two `Migrations/` folders under that one project - one per engine - since EF Core does not support a unified migration history across providers).
- `EnableRetryOnFailure` and (for SQL Server) `CommandTimeoutSeconds` apply exactly as they did in the pre-migration `IdentityService.Infrastructure.Postgres`/`.SqlServer` projects.

## Failure Behavior
- Postgres: a missing/blank `Host` or `Database` fails explicitly via `InvalidOperationException` before any connection attempt - this is new validation rigor the original inline pattern never had.
- SQL Server: a configured username without a password fails explicitly via `InvalidOperationException`, matching `SqlServerConnectionStringFactory`'s original behavior exactly; leaving both empty falls back to Integrated Security.

## Documentation
- README and all four specs have reciprocal English/Persian links and describe current package IDs, scope, and the hand-rolled patterns this package replaces.

## Last Updated
- 2026-10-04
