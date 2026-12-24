[فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# OrderService Runtime Migration Checklist

## Purpose
Track OrderService runtime migration against `scripts/RUNTIME_MIGRATION_CHECKLIST_TEMPLATE.md` and record objective evidence for completed versus blocked items.

## Scope
- Local runtime audit and cleanup for OrderService
- Runtime config/secret/discovery classification
- Bootstrap/fail-fast verification in startup and DI wiring
- Runtime evidence status for Consul/Vault/discovery verification

## Prerequisites
- Access to OrderService source files and specs
- Access to runtime Consul/Vault/discovery endpoints and credentials for final operational verification

## Configuration
- Service: `OrderService`
- Consul prefix: `nikplus/online-shop/prd/order-service`
- Vault secret path: `nikplus/online-shop/prd/order-service`
- Discovery service name: `order-service`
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
- [x] No direct base URL exists in `appsettings.json`; compatibility base URLs exist only in `.env` as fallback (`SEPIDAR_BASE_URL`, `IDENTITY_BASE_URL`, `CUSTOMER_BASE_URL`, `CATALOG_BASE_URL`).
- [x] Service-to-service targets are discovery-first under `ServiceDiscovery:Services`.
- [x] Centralized config loading path is via `AddConfigLoaderExtension(...)` before options binding.
- [x] Secret loading path is through Vault via `SecretStoreExtension`.
- [x] Service communications are discovery-first and fallback-enabled only when discovery returns no healthy endpoint.
- [x] Added missing `ServiceDiscovery:Services:Catalog` contract to local runtime defaults.
- [x] Synced runtime-consumed env-style secret keys in Vault (`RABBITMQ_*`, `REDIS_*`, `SQLSERVER_*`, `SERVICE_AUTH_CLIENT_*`).

## 3) Discovery Registration and Validation
- [ ] Verified service registration exists in Consul with healthy check.
  - blocked: `order-service` has no active passing registration in Consul.
- [ ] Verified canonical `ServiceID` format `<company>-<env>-<project>-<service>-<port>`.
  - blocked: no active registration found for `order-service`.
- [ ] Verified canonical `CheckID` format `service:<ServiceID>`.
  - blocked: no active registration found for `order-service`.
- [ ] Verified canonical `Check.Name` format `<service-name>-health`.
  - blocked: no active registration found for `order-service`.
- [x] Discovery consumer config structure exists under `ServiceDiscovery:Services` for dependencies (`Sepidar`, `Identity`, `Customer`, `Catalog`).

## 4) Code and Extensions
- [x] Startup uses standard centralized runtime extensions: `ConfigLoaderExtension`, `ConfigCenterExtension`, `SecretStoreExtension`, `ServiceDiscoveryExtension`.
- [x] Runtime consumers read from `IConfiguration` merged sources.
- [x] OrderService DI/client wiring is discovery-first and preserves compatibility fallback.
- [x] Removed duplicate `AddEventBusExtension` registration from startup.

## 5) Fallback and Fail-Fast
- [x] Fallback behavior is explicit for dependency URL resolution when discovery has no healthy endpoint.
- [x] Error/failure paths remain explicit (no silent swallow in startup bootstrap path).
- [x] Dependency/service-name context is included in discovery resolution exceptions.

## 6) Final Local Cleanup
- [x] `appsettings.json` keeps local non-sensitive defaults.
- [x] `.env` keeps bootstrap/provider keys and compatibility fallback URLs only.

## 7) Documentation and Spec-Driven Updates
- [x] Runtime migration specs/changelog updated under `OrderService/docs/specs` (EN/FA pair).
- [x] Service-specific runtime migration checklist created (this file + FA pair).
- [x] Global checklist alignment reviewed against `docs/RUNTIME_MIGRATION_CHECKLIST.md`.

## 8) CI/CD Sync and Governance
- [x] Deploy flow derives service suffix for centralized paths (`.../order-service`) from shared CI variables.
- [x] Shared CI provider keys are used (`CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`).
- [x] Local service version metadata was bumped and synchronized (`ORDER_APP_VERSION` + `OrderService.Api.csproj`).
- [ ] Pre-build/pipeline gates for runtime evidence enforcement confirmed in target runtime pipeline execution.
  - blocked: requires running pipeline in target environment.

## 9) Tests and Evidence
- [ ] Local build executed for OrderService in this run.
  - skipped by request.
- [ ] Real smoke test executed against a deployed config/secret-dependent business endpoint.
  - blocked: service is not healthy yet in runtime.
- [x] Objective evidence captured for Consul read under service prefix.
- [x] Objective evidence captured for Vault read (`200`) for service secret path.
- [ ] Objective evidence captured for discovery `passing` state.
  - blocked: no passing `order-service` entry currently.

## Validation / Verification
- Local verification completed:
  - `OrderService/OrderService.Api/Program.cs` loads config providers and calls `AddConfigLoaderExtension()` before config-dependent registrations.
  - `OrderService/OrderService.Api/appsettings.json` keeps non-sensitive defaults and discovery-consumer subtree.
  - `OrderService/OrderService.Api/.env` retains centralized provider bootstrap keys and fallback URLs only.
  - `.gitlab-ci.yml` `deploy:order-service` now injects shared centralized provider keys and derives order-specific suffix paths.
- Runtime verification completed on `2026-04-14` via SSH host access:
  - successful Consul read under `nikplus/online-shop/prd/order-service`
  - missing Consul discovery-consumer subtree for `Catalog` was provisioned and verified
  - successful Vault read (`200`) under `nikplus/online-shop/prd/order-service`
  - discovery `passing` for `order-service` is currently missing (blocked)

## Troubleshooting
- If discovery stays empty for `order-service`, verify service runtime health first (`/health`), then Consul registration lifecycle.
- If startup loops before registration, verify DB host reachability and bootstrap keys injected by `.env` and CI deploy sync.
- If centralized values are missing at runtime, verify:
  - `CONFIG_CENTER_PREFIX` and `SECRET_STORE_PATH`
  - Consul/Vault token policies (`401/403`)
  - call order of `AddConfigLoaderExtension()` before options binding

## Change Log
- 2026-04-14: Added OrderService-specific runtime migration checklist and recorded objective runtime evidence (Consul read + Vault 200 + discovery blocked status).

## Ownership
- Owner: OrderService Team
- Reviewers: Platform Engineering, DevOps

## Status Summary
- Migration implementation status (repository scope): complete
- Operational migration verification status (runtime evidence scope): incomplete (blocked by missing discovery passing registration)
