[فارسی](./overview.fa.md)

# SepidarGateway Runtime Migration Overview

## Scope
- Service: `SepidarGateway`
- Default port: `5090`
- API prefix: `v1/api`
- Runtime migration target: centralized config via Consul, centralized secrets via Vault, bootstrap merge via `AddConfigLoaderExtension(...)`

## Responsibilities
- Provide Sepidar device register/login endpoints and protected upstream proxy routes.
- Keep JWT validation and Sepidar integration settings configurable through centralized providers.
- Keep fallback-safe startup for non-sensitive settings when centralized providers are temporarily unavailable.
- Keep reconstructable downstream curl diagnostics Debug-only and mask authorization values before formatting.

## Runtime Dependencies
- Ocelot route configuration
- Config loader (`ConfigLoaderExtension`)
- Consul (`ConfigCenterExtension`)
- Vault (`SecretStoreExtension`)

## Migration Invariants
- `AddConfigLoaderExtension(...)` executes before config-dependent registrations.
- `appsettings.json` keeps non-sensitive fallback defaults.
- `.env` keeps bootstrap/provider connectivity and version values only.

## Last Updated
- 2026-08-05
