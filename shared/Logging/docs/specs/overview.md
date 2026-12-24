[فارسی](./overview.fa.md)

# Logging Overview Spec

## Goal
Define scope and responsibilities for the Logging shared extension.

## Scope
- Runtime behavior exposed by this extension.
- Dependency-injection and integration boundaries.
- Expected configuration and compatibility expectations.
- Optional file logging for native service installs when `COREVIA_LOG_DIR` is present.
- Bounded native service logs with a 50 MiB default file limit and zero retained archives.

- Production category filtering that preserves application Information events while reducing framework request noise.

## Non-Goals
- Service-specific business logic.
- Cross-service API contract ownership.

## Last Updated
- 2026-06-17

- 2026-08-05
