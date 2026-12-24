[فارسی](./overview.fa.md)

# DatabaseConnection Overview Spec

## Goal
Define the `Corevia.Kit.DatabaseConnection.*` package area for connection-string building and
EF Core provider selection across the two SQL engines in use across Market: Postgres and SQL
Server.

## Package Boundary
- `Corevia.Kit.DatabaseConnection.Abstractions`
- `Corevia.Kit.DatabaseConnection.Core`
- `Corevia.Kit.DatabaseConnection.Providers.Postgres`
- `Corevia.Kit.DatabaseConnection.Providers.SqlServer`

## Scope
- Building a valid connection string for Postgres or SQL Server from resolved host/port/database/username/password settings.
- Selecting and configuring the matching EF Core provider (`UseNpgsql`/`UseSqlServer`), including the engine-specific tuning each had before migration (migrations assembly, retry-on-failure, SQL Server command timeout).
- A single registration entry point, `AddCoreviaDatabase<TContext>(IConfiguration, Action<CoreviaDatabaseOptions>?)`, so a consuming service never branches on engine itself and ends up with one Infrastructure/Database project instead of one project per engine.
- Dependency-injection and runtime integration owned by this area.

## Non-Goals
- Any Sepidar/ERP/vendor-specific connector concern. A broader "unified external-system connector" abstraction spanning Sepidar/ERP-vendor selection was explicitly considered and rejected as premature abstraction; the per-service Domain Port + Infrastructure Adapter pattern already used for `SepidarRest`/`SepidarDB` already provides correct vendor-swap isolation without a new Kit layer.
- Port-1 (ERP data) adapters such as `SepidarRest`/`SepidarDB` are not collapsed by this package: they remain genuinely different Adapters (HTTP vs. direct SQL to a fixed, non-selectable vendor database), not a provider choice.
- Support for a third SQL engine. Scope is deliberately limited to the two engines in active use.
- Owning or generating EF Core migrations; migrations remain owned by the consuming service's DbContext project (see Acceptance for the per-engine `Migrations/` folder guidance).
- Service-specific business policy or ownership of runtime credentials/environment composition.

## Replaces (Kit-First Rule)
- `shared/SqlServerConnection`'s `SqlServerConnectionStringFactory.Build(host, port, database, user, password)`, previously consumed via `ProjectReference` by `IdentityService.Infrastructure.SqlServer` and the `*.Infrastructure.SepidarDB` projects of `CustomerService`, `InvoiceService`, `CatalogService`, `OrderService`.
- The unvalidated inline Postgres connection-string pattern duplicated by every Postgres-using service (`IdentityService.Infrastructure.Postgres`, `BasketService.Infrastructure.Postgres`, `DidarSyncService`, and others).
- The "one `Infrastructure.Postgres` project + one `Infrastructure.SqlServer` project per service" pattern itself, since `AddCoreviaDatabase<TContext>` also absorbs EF-provider selection.

See `docs/specs/market-shared-documentation-migration-audit.md` (Pending Decisions) in the repo root for the full decision record, including the 2026-10-04 revision that added EF-provider selection to this package's scope.

## Compatibility
New package area; no prior public namespace to preserve compatibility with.

## Last Updated
- 2026-10-04
