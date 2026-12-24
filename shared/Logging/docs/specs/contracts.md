[فارسی](./contracts.fa.md)

# Logging Contracts Spec

## Public Contract
- Dependency-injection extension method and exported abstractions are the public contract surface.

## Behavioral Contract
- Extension behavior must remain backward compatible unless explicitly versioned.
- Configuration and provider validation must fail fast with clear errors.
- `AddLoggingExtension()` must keep console logging enabled.
- When `COREVIA_LOG_DIR` is set and non-empty, `AddLoggingExtension()` must add a file logger that writes service-owned logs to `service.log` under that directory.
- File logging must create the target directory if it does not exist and must allow concurrent read access for installer/support tooling.
- `service.log` must roll over at 50 MiB by default and must not retain archive files by default; `COREVIA_LOG_MAX_BYTES` and `COREVIA_LOG_RETENTION` may override these limits.
- An existing oversized `service.log` must be normalized during provider startup; cleanup must not depend on a later log event.
- When `COREVIA_LOG_DIR` is absent, file logging must remain disabled and existing console-only behavior must continue.

- Outside Production the minimum level remains Information with no additional category suppression.
- In Production, `Microsoft.AspNetCore`, `Microsoft.EntityFrameworkCore`, `System.Net.Http.HttpClient`, and `Ocelot` require Warning or higher.
- Application-owned Information events remain enabled in Production.

## Compatibility Contract
- Must remain compatible with consuming services using current public API.
- Breaking changes require version bump and changelog/spec updates.

## Last Updated
- 2026-06-17

- 2026-08-05
