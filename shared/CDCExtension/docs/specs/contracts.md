[فارسی](./contracts.fa.md)

# CDCExtension Contracts Spec

## Public Contract
- Dependency-injection extension method and exported abstractions are the public contract surface.

## Behavioral Contract
- Extension behavior must remain backward compatible unless explicitly versioned.
- Configuration and provider validation must fail fast with clear errors.
- When `CDC:AutoEnableCDC=true`, the SQL Server reader must enable CDC for the current database and mapped source tables on startup.
- Before enabling database CDC, the SQL Server reader must repair an invalid `dbo` owner mapping or unresolved database owner by assigning ownership of the current database to the current login, when that login has permission to perform the repair.
- When `CDC:AutoEnableCDC=true`, the SQL Server reader must attempt to start the CDC capture job through `sys.sp_cdc_start_job` before relying on SQL Server Agent service-control APIs.
- If SQL Server Agent service-control is unsupported or unavailable but the CDC capture job can start or is already running, the reader must not log a misleading Agent failure warning.
- If ownership repair or CDC enablement is not permitted, the extension must return an explicit setup failure that includes the SQL Server error without hiding the polling failure.
- In `ChangeTracking` provider mode, database enablement must be read from `sys.change_tracking_databases` for the current `DB_ID()`; the reader must not depend on a non-existent `sys.databases.is_change_tracking_on` column.

## Compatibility Contract
- Must remain compatible with consuming services using current public API.
- Breaking changes require version bump and changelog/spec updates.

## Last Updated
- 2026-08-25
