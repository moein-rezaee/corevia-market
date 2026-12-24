[فارسی](./acceptance.fa.md)

# Logging Acceptance Spec

## Scenario 1: Registration
- Given valid configuration exists
- When extension registration method executes
- Then required services are resolved from DI

## Scenario 2: Runtime Behavior
- Given extension is configured
- When a consumer uses the extension contract
- Then behavior matches documented extension responsibilities

## Scenario 2A: Native Service File Logs
- Given `COREVIA_LOG_DIR` points to a writable service log directory
- When `AddLoggingExtension()` registers logging providers
- Then service logs are appended to `<COREVIA_LOG_DIR>/service.log`
- And support tooling can read the file while the service is running

## Scenario 2B: File Log Bound
- Given a service writes more than 50 MiB and no override environment variables are set
- When the next log line is written
- Then `service.log` is rolled over
- And no default archive file is retained

## Scenario 2C: Existing Oversized File
- Given an existing `service.log` is larger than the effective limit before startup
- When the file provider initializes
- Then the oversized file is removed or rotated immediately

## Scenario 4: Production Noise Filtering
- Given the host environment is Production
- When the logging extension is registered
- Then framework, Entity Framework, HTTP client, and Ocelot events below Warning are filtered
- And application Information events remain enabled

## Scenario 3: Failure Behavior
- Given invalid or missing critical configuration
- When extension initializes
- Then failure is explicit with actionable error details

## Last Updated
- 2026-06-17

- 2026-08-05
