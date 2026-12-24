[فارسی](./changelog.fa.md)

# DatabaseConnection Changelog Spec

## 2026-10-04
- Initial implementation of `Corevia.Kit.DatabaseConnection.{Abstractions,Core,Providers.Postgres,Providers.SqlServer}` v1.0.0, resolving the Pending Decision recorded in `docs/specs/market-shared-documentation-migration-audit.md` (including its 2026-10-04 revision that added EF-provider selection to scope).
- `Providers.Postgres` ports the inline, unvalidated Postgres connection-string pattern duplicated across Market services and adds Host/Database validation it never had.
- `Providers.SqlServer` ports `shared/SqlServerConnection`'s `SqlServerConnectionStringFactory.Build` behavior exactly (Integrated-Security fallback, username/password validation).
- `Core` exposes the single `AddCoreviaDatabase<TContext>` registration entry point that resolves the configured provider and dispatches to the matching provider's connection-string builder and EF Core `UseNpgsql`/`UseSqlServer` registration.

## Compatibility Note
New package area; no prior public namespace to preserve compatibility with.
