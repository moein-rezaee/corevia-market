[فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# InvoiceService Runtime Migration Checklist

## Purpose
Track InvoiceService runtime migration against `scripts/RUNTIME_MIGRATION_CHECKLIST_TEMPLATE.md` and record objective evidence for completed versus blocked items.

## Scope
- Local runtime audit and cleanup for InvoiceService
- Runtime config/secret/discovery classification
- Bootstrap/fail-fast verification in startup and DI wiring
- Runtime evidence status for Consul/Vault/discovery verification

## Prerequisites
- Access to InvoiceService source files and specs
- Access to runtime Consul/Vault/discovery endpoints and credentials for final operational verification

## Configuration
- Service: `InvoiceService`
- Consul prefix: `nikplus/online-shop/prd/invoice-service`
- Vault secret path: `nikplus/online-shop/prd/invoice-service`
- Discovery service name: `invoice-service`
- Health endpoint: `/health`

## Runtime Migration Checklist Status

## 1) Cleanup and Classification
- [x] Reviewed `appsettings.json`, real `.env`, `docker-compose.yml`, `Program.cs`, and option classes.
- [x] Removed unused/duplicate/dead runtime keys from local `.env` (bootstrap-focused file retained).
- [x] Classified runtime values:
  - [x] non-sensitive config -> Consul
  - [x] secrets -> Vault
  - [x] discovery metadata -> Consul service discovery operational registration

## 2) Migration and Standardization
- [x] Non-sensitive config is mapped to Consul contracts.
- [x] No direct base URL exists in `appsettings.json`; compatibility base URLs exist only in `.env` as fallback (`SEPIDAR_BASE_URL`, `IDENTITY_BASE_URL`, `CUSTOMER_BASE_URL`, `ORDER_BASE_URL`, `SEPIDAR_GATEWAY_BASE_URL`, `CATALOG_BASE_URL`).
- [x] Service-to-service targets are discovery-first under `ServiceDiscovery:Services`.
- [x] Centralized config loading path is via `AddConfigLoaderExtension(...)` before options binding.
- [x] Secret loading path is through Vault via `SecretStoreExtension`.
- [x] Added missing discovery consumer contracts for dependencies (`Order`, `Catalog`).

## 3) Discovery Registration and Validation
- [x] Verified service registration exists in Consul with healthy check.
- [x] Verified canonical `ServiceID` format `<company>-<env>-<project>-<service>-<port>`.
- [x] Verified canonical `CheckID` format `service:<ServiceID>`.
- [x] Verified canonical `Check.Name` format `<service-name>-health`.
- [x] Discovery consumer config structure exists under `ServiceDiscovery:Services` for dependencies (`Sepidar`, `Identity`, `Customer`, `Order`, `Catalog`).

## 4) Code and Extensions
- [x] Startup uses standard centralized runtime extensions: `ConfigLoaderExtension`, `ConfigCenterExtension`, `SecretStoreExtension`, `ServiceDiscoveryExtension`.
- [x] Runtime consumers read from `IConfiguration` merged sources.
- [x] InvoiceService DI/client wiring is discovery-first and preserves compatibility fallback.
- [x] Added missing `ServiceDiscoveryExtension` project references in Invoice projects using discovery contracts.

## 5) Fallback and Fail-Fast
- [x] Fallback behavior is explicit for dependency URL resolution when discovery has no healthy endpoint.
- [x] Error/failure paths remain explicit (no silent swallow in startup bootstrap path).
- [x] Dependency/service-name context is included in discovery resolution exceptions.

## 6) Final Local Cleanup
- [x] `appsettings.json` keeps local non-sensitive defaults.
- [x] `.env` keeps bootstrap/provider keys and compatibility fallback URLs only.

## 7) Documentation and Spec-Driven Updates
- [x] Runtime migration changelog/specs updated under `InvoiceService/docs/specs` (EN/FA pair).
- [x] Service-specific runtime migration checklist created (this file + FA pair).
- [x] Global checklist alignment reviewed against `docs/RUNTIME_MIGRATION_CHECKLIST.md`.

## 8) CI/CD Sync and Governance
- [x] Deploy flow derives service suffix for centralized paths (`.../invoice-service`) from shared CI variables.
- [x] Shared CI provider keys are used (`CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`).
- [x] Local service version metadata was bumped and synchronized (`INVOICE_APP_VERSION` + `InvoiceService.Api.csproj`).
- [ ] Pre-build/pipeline gates for runtime evidence enforcement confirmed in target runtime pipeline execution.
  - blocked: requires running pipeline in target environment.

## 9) Tests and Evidence
- [ ] Local build executed for InvoiceService in this run.
  - skipped by request.
- [ ] Real smoke test executed against a deployed config/secret-dependent business endpoint.
- [x] Objective evidence captured for Consul read under service prefix.
- [x] Objective evidence captured for Vault read (`200`) for service secret path.
- [x] Objective evidence captured for discovery `passing` state.

## Validation / Verification
- Local verification completed:
  - `InvoiceService/InvoiceService.Api/Program.cs` loads config providers and calls `AddConfigLoaderExtension()` before config-dependent registrations.
  - `InvoiceService/InvoiceService.Api/appsettings.json` keeps non-sensitive defaults and discovery-consumer subtree.
  - `InvoiceService/InvoiceService.Api/.env` retains centralized provider bootstrap keys and fallback URLs only.
  - `.gitlab-ci.yml` `deploy:invoice-service` now injects shared centralized provider keys and derives invoice-specific suffix paths.
- Runtime verification status:
  - Consul read under `nikplus/online-shop/prd/invoice-service` returned HTTP `200`.
  - Vault read for `kv/data/nikplus/online-shop/prd/invoice-service` returned HTTP `200`.
  - Consul discovery registration is active with `ServiceID=nikplus-prd-online-shop-invoice-service-5272` and health checks in `passing` state.
  - Misplaced sensitive keys were removed from Consul app-config and synchronized to Vault with canonical `UPPER_CASE` secret keys.

## Troubleshooting
- If discovery stays empty for `invoice-service`, verify service runtime health first (`/health`), then Consul registration lifecycle.
- If centralized values are missing at runtime, verify:
  - `CONFIG_CENTER_PREFIX` and `SECRET_STORE_PATH`
  - Consul/Vault token policies (`401/403`)
  - call order of `AddConfigLoaderExtension()` before options binding
- If cross-service clients fail to resolve, verify `ServiceDiscovery:Services:<Dependency>` entries for `Sepidar`, `Identity`, `Customer`, `Order`, `Catalog`.

## Change Log
- 2026-04-15: Added InvoiceService-specific runtime migration checklist and recorded migration status/evidence for centralized runtime sync.
- 2026-04-15: Completed operational re-sync on runtime host: fixed provider token injection for InvoiceService, moved misplaced sensitive keys (`redis-*`, `sqlserver-*`) out of Consul and into Vault, corrected `service-auth/client-id` config key in Consul, and registered healthy Consul discovery entry for `invoice-service`.

## Ownership
- Owner: InvoiceService Team
- Reviewers: Platform Engineering, DevOps

## Status Summary
- Migration implementation status (repository scope): complete
- Operational migration verification status (runtime evidence scope): complete
