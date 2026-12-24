[فارسی](./overview.fa.md)

# Gateway Runtime Migration Overview

## Scope
- Service: `Gateway`
- Default port: `5280`
- API prefix: `v1/api`
- Runtime migration target: centralized config via Consul, centralized secrets via Vault, bootstrap merge via `AddConfigLoaderExtension(...)`

## Responsibilities
- Provide unified API routing/aggregation for downstream services.
- Keep JWT validation and swagger aggregation settings configurable through centralized providers.
- Keep fallback-safe startup for non-sensitive settings when providers are temporarily unavailable.

## Runtime Dependencies
- Ocelot route fragments
- Config loader (`ConfigLoaderExtension`)
- Consul (`ConfigCenterExtension`)
- Vault (`SecretStoreExtension`)

## Migration Invariants
- `AddConfigLoaderExtension(...)` executes before config-dependent registrations.
- `appsettings.json` keeps non-sensitive fallback defaults.
- `.env` keeps bootstrap/provider connectivity and non-sensitive runtime values only.

## Last Updated
- 2026-04-09
