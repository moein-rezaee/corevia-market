[فارسی](./README.fa.md)

# CDCExtension

## Purpose
Provides shared Change Data Capture (CDC) primitives and hosted polling infrastructure for extension consumers.

## Scope
- CDC reader abstractions and base contracts
- Polling hosted service and table/entity mapping primitives
- Integration-event handoff compatibility with EventBus

## Prerequisites
- SQL Server connection login has enough permission to repair database ownership and enable CDC when `CDC:AutoEnableCDC=true`.
- Required connection and polling options are configured by the consumer service.

## Configuration
- Consumers provide CDC options through their own runtime configuration.
- Sensitive values must be supplied via environment variables.

## Run / Usage
- Register the extension through its `DependencyInjection` entry point.
- Configure mappings and polling intervals in the consumer service.

## Validation / Verification
- Verify polling starts and reads CDC changes without errors.
- Verify integration events are emitted/handled as expected.

## Troubleshooting
- Confirm SQL CDC is enabled and the capture instance exists.
- The extension starts the CDC capture job directly before trying SQL Server Agent service-control APIs; a service-control failure is only actionable when the capture job cannot be started or detected as running.
- If setup fails with SQL Server error 15517, confirm the service login can run database ownership repair and CDC setup.
- Check connection, permissions, and polling interval values.

## Change Log
- 2026-07-03: Started SQL Server CDC capture jobs directly before SQL Server Agent service-control fallback to avoid misleading Agent warnings.
- 2026-06-15: Added automatic SQL Server invalid `dbo` ownership repair before CDC database enablement.
- 2026-04-08: Added repository-standard documentation and extension specs baseline.

## Ownership
- Platform Engineering
