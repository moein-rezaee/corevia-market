[فارسی](./acceptance.fa.md)

# CDCExtension Acceptance Spec

## Scenario 1: Registration
- Given valid configuration exists
- When extension registration method executes
- Then required services are resolved from DI

## Scenario 2: Runtime Behavior
- Given extension is configured
- When a consumer uses the extension contract
- Then behavior matches documented extension responsibilities

## Scenario 3: Failure Behavior
- Given invalid or missing critical configuration
- When extension initializes
- Then failure is explicit with actionable error details

## Scenario 4: SQL Server CDC Auto Bootstrap
- Given `CDC:AutoEnableCDC=true` and the current SQL Server database has CDC disabled
- When the SQL Server CDC reader starts setup
- Then it repairs an invalid `dbo` owner mapping or unresolved database owner when permitted and enables CDC for the database and mapped source tables
- And when the repair or CDC setup is not permitted, the setup result reports an explicit failure
- And when SQL Server Agent service-control is unsupported but `sys.sp_cdc_start_job` succeeds or reports the capture job is already running, no Agent failure warning is logged
- And when both capture-job start and Agent service-control start fail, the reader logs an explicit warning that CDC capture may not advance automatically

## Scenario 5: SQL Server Express Change Tracking
- Given provider mode is `ChangeTracking` on SQL Server Express
- When the reader checks or enables tracking for the current database
- Then it queries `sys.change_tracking_databases` using the current `DB_ID()` and continues without an invalid-column failure

## Last Updated
- 2026-08-25
