[فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# CustomerService Runtime Migration Checklist

## Purpose
Track CustomerService runtime migration against `scripts/RUNTIME_MIGRATION_CHECKLIST_TEMPLATE.md` and record objective evidence for what is complete versus blocked.

## Scope
- Local runtime audit and cleanup for CustomerService
- Runtime config/secret/discovery classification
- Bootstrap/fail-fast verification in startup and DI wiring
- Runtime evidence status for Consul/Vault/discovery verification

## Prerequisites
- Access to CustomerService source files and specs
- Access to runtime Consul/Vault/discovery endpoints and credentials for final operational verification

## Configuration
- Service: `CustomerService`
- Consul prefix: `nikplus/online-shop/prd/customer-service`
- Vault secret path: `nikplus/online-shop/prd/customer-service`
- Discovery service name: `customer-service`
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
- [x] No direct base URL exists in `appsettings.json`; compatibility base URLs exist only in `.env` as fallback (`SEPIDAR_BASE_URL`, `IDENTITY_BASE_URL`).
- [x] Service-to-service targets are discovery-first under `ServiceDiscovery:Services`.
- [x] Centralized config loading path is via `AddConfigLoaderExtension(...)` before options binding.
- [x] Secret loading path is through Vault via `SecretStoreExtension`.
- [x] Service communications are discovery-first and fallback-enabled only when discovery returns no healthy endpoint.
- [x] Verified no incorrect extra runtime keys in real Consul/Vault for this service.

## 3) Discovery Registration and Validation
- [x] Verified service registration exists in Consul with healthy check.
- [x] Verified canonical `ServiceID` format `<company>-<env>-<project>-<service>-<port>`.
- [x] Verified canonical `CheckID` format `service:<ServiceID>`.
- [ ] Verified canonical `Check.Name` format `<service-name>-health`.
  - observed value: `Service 'customer-service' check`
- [x] Verified no duplicate registrations remain for `customer-service`.
- [x] Discovery consumer config structure exists under `ServiceDiscovery:Services` for dependencies (`Sepidar`, `Identity`).
- [x] Verified no direct base URL values remain in real Consul/Vault except explicit fallback contracts.

## 4) Code and Extensions
- [x] Startup uses standard centralized runtime extensions: `ConfigLoaderExtension`, `ConfigCenterExtension`, `SecretStoreExtension`, `ServiceDiscoveryExtension`.
- [x] Runtime consumers read from `IConfiguration` merged sources.
- [x] CustomerService DI/client wiring is discovery-first and preserves compatibility fallback.
- [x] End-to-end startup wiring remains cohesive at code/config level.

## 5) Fallback and Fail-Fast
- [x] Fallback behavior is explicit and observable through logs when providers are unavailable.
- [x] Error/failure paths are integrated with shared `Logging` and `ErrorHandling`.
- [x] Dependency/service-name context is included in discovery fallback messages.

## 6) Final Local Cleanup
- [x] `appsettings.json` keeps local non-sensitive defaults.
- [x] `.env` keeps bootstrap/provider keys and compatibility fallback URLs only.

## 7) Documentation and Spec-Driven Updates
- [x] Runtime migration specs exist and are updated under `CustomerService/docs/specs` (EN/FA pair).
- [x] Service-specific runtime migration checklist created (this file + FA pair).
- [x] Global checklist alignment reviewed against `docs/RUNTIME_MIGRATION_CHECKLIST.md`.

## 8) CI/CD Sync and Governance
- [x] Deploy flow derives service suffix for centralized paths (`.../customer-service`) from shared CI variables.
- [x] Shared CI provider keys are used (`CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`).
- [ ] Pre-build/pipeline gates for runtime evidence enforcement confirmed in target runtime pipeline execution.
  - blocked: requires running pipeline in target environment.

## 9) Tests and Evidence
- [ ] Local build executed for CustomerService in this run.
- [ ] Real smoke test executed against a deployed config/secret-dependent business endpoint.
- [x] Objective evidence captured for Consul read, Vault read (`200`), and discovery `passing`.
- [x] Objective evidence captured for canonical `ServiceID` and `CheckID` in Consul.

## Validation / Verification
- Local verification completed:
  - `CustomerService/CustomerService.Api/Program.cs` loads base providers, calls `AddConfigLoaderExtension()` early, then registers config-dependent services.
  - `CustomerService/CustomerService.Api/appsettings.json` contains non-sensitive defaults and discovery-consumer subtree.
  - `CustomerService/CustomerService.Api/.env` retains centralized provider bootstrap keys and service app version.
  - `CustomerService/docker-compose.yml` exposes `/health` for container health checks.
- Runtime verification status:
  - completed via SSH on `2026-04-14` using runtime host localhost access (inside `customer-service` container for provider DNS reachability).
  - remaining non-compliant item: discovery `Check.Name` is `Service 'customer-service' check` and should be normalized to `customer-service-health`.

## Troubleshooting
- If centralized values are missing at runtime, verify:
  - `CONFIG_CENTER_PREFIX` and `SECRET_STORE_PATH`
  - Consul/Vault token policies (`401/403`)
  - call order of `AddConfigLoaderExtension()` before options binding
- If discovery resolution fails, verify:
  - `ServiceDiscovery:Services:Sepidar` and `ServiceDiscovery:Services:Identity`
  - service registration health in Consul
  - fallback URLs exist only for compatibility paths

## Change Log
- 2026-04-14: Added CustomerService-specific runtime migration checklist with explicit complete/blocked status based on current local/runtime evidence availability.
- 2026-04-14: Collected real runtime evidence over SSH (Consul read, Vault `200`, discovery passing, canonical `ServiceID`/`CheckID`) and updated checklist statuses.
- 2026-04-14: Recorded remaining discovery naming gap for `Check.Name` (`Service 'customer-service' check` vs required `customer-service-health`).

## Ownership
- Owner: CustomerService Team
- Reviewers: Platform Engineering, DevOps

## Status Summary
- Migration implementation status (repository scope): complete
- Operational migration verification status (runtime evidence scope): complete except discovery `Check.Name` normalization
