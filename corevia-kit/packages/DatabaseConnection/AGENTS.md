# AGENTS - DatabaseConnection

Applies to `packages/DatabaseConnection/`.

## Spec Rule

- Keep package-area specs in `docs/specs/`.
- Any behavior or contract change must update:
  - `docs/specs/overview.md`
  - `docs/specs/contracts.md`
  - `docs/specs/acceptance.md`

## Architecture Rule

- Keep public contracts (enums, options, settings POCOs) in `Corevia.Kit.DatabaseConnection.Abstractions`.
- Keep the single `AddCoreviaDatabase<TContext>` registration entry point and engine-resolution glue in `Corevia.Kit.DatabaseConnection.Core`.
- Keep concrete connection-string building and the `UseNpgsql`/`UseSqlServer` EF Core registration extension for each engine in its own `Corevia.Kit.DatabaseConnection.Providers.*` package.
- This package knows nothing about Sepidar, ERPs, or any vendor. Do not add vendor-specific or Sepidar-specific concerns here; Port-1 (ERP data) adapters stay out of scope (see the package overview spec).
- Do not add a third engine/provider without updating the Pending Decisions / Migration Matrix record in `docs/specs/market-shared-documentation-migration-audit.md` first.

## Documentation Governance Rule

- Keep bilingual documentation pairs synchronized (`.md` + `.fa.md`).
- Keep extension specs and changelog updated in the same change.
