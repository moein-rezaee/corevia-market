[فارسی](./overview.fa.md)

# CDCExtension Overview Spec

## Goal
Define scope and responsibilities for the CDCExtension shared extension.

## Scope
- Runtime behavior exposed by this extension.
- Dependency-injection and integration boundaries.
- Expected configuration and compatibility expectations.
- SQL Server CDC bootstrap for databases and mapped source tables.
- SQL Server CDC capture activation, including direct capture-job start before SQL Server Agent service-control fallback.
- SQL Server Change Tracking support for editions such as Express, with database enablement detected through `sys.change_tracking_databases`.

## Non-Goals
- Service-specific business logic.
- Cross-service API contract ownership.

## Last Updated
- 2026-08-25
