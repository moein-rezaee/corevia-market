[فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# CatalogService Runtime Migration Checklist

## Purpose
Track CatalogService runtime migration against `scripts/RUNTIME_MIGRATION_CHECKLIST_TEMPLATE.md` and record objective evidence for completed versus blocked items.

## Scope
- CatalogService runtime config/secret/discovery migration
- Local file cleanup (`.env`, `appsettings.json`, deploy wiring)
- Runtime verification in target environment

## Configuration
- Service: `CatalogService`
- Consul prefix: `nikplus/online-shop/prd/catalog-service`
- Vault secret path: `nikplus/online-shop/prd/catalog-service`
- Discovery service name: `catalog-service`
- Health endpoint: `/health`

## Runtime Migration Checklist Status

## 1) Cleanup and Classification
- [x] Reviewed `appsettings.json`, real `.env`, `docker-compose.yml`, `Program.cs`, and option classes.
- [x] Converted repository `.env` to bootstrap/provider keys plus compatibility fallback URLs.
- [x] Classified runtime values:
  - [x] non-sensitive config -> Consul
  - [x] secrets -> Vault
  - [x] discovery metadata -> Consul service discovery registration/checks

## 2) Migration and Standardization
- [x] Added `ServiceDiscovery:Services` defaults for `Sepidar` and `Identity` in appsettings.
- [x] Kept direct base URLs only as compatibility fallback (`SEPIDAR_BASE_URL`, `IDENTITY_BASE_URL`).
- [x] Startup keeps `AddConfigLoaderExtension(...)` before config-dependent registrations.
- [x] Updated deploy pipeline to inject shared provider keys and derive catalog-specific Consul/Vault suffixes.
- [x] Verified required non-sensitive keys are present under real Consul prefix.

## 3) Discovery Registration and Validation
- [x] Verified service registration exists in Consul with passing health.
- [x] Verified canonical `ServiceID` format `<company>-<env>-<project>-<service>-<port>`.
- [x] Verified canonical `CheckID` format `service:<ServiceID>`.
- [x] Verified canonical `Check.Name` format `<service-name>-health`.
- [x] Verified no duplicate registrations remain for `catalog-service`.

## 4) Code and Extensions
- [x] Uses `AddConfigLoaderExtension(...)` in API startup before options binding.
- [x] Uses `ServiceDiscoveryExtension` and discovery-first upstream resolution (`ResolveBaseUrlOrThrow`).
- [x] Keeps compatibility fallback to direct URL keys for temporary provider/discovery outages.

## 5) Fallback and Fail-Fast
- [x] Runtime dependency resolution is discovery-first with explicit fallback behavior.
- [x] Shared `Logging` and `ErrorHandling` pipeline is enabled in API startup.
- [x] Runtime token-based provider readability validated for CatalogService.

## 6) Final Local Cleanup
- [x] Repository `.env` cleaned to bootstrap/provider + fallback + app version.
- [x] `appsettings.json` keeps non-sensitive defaults.

## 7) Documentation and Spec-Driven Updates
- [x] Added CatalogService runtime migration checklist docs (EN/FA).
- [x] Updated README (EN/FA) environment contract to centralized runtime model.
- [x] Updated service spec changelog (EN/FA) for runtime migration progress.

## 8) CI/CD Sync and Governance
- [x] Deploy job now injects shared provider variables and derives `.../catalog-service` suffix.
- [ ] Pre-build/pipeline enforcement of runtime evidence validated in an actual pipeline run.

## 9) Tests and Evidence
- [ ] Local build executed in this run.
- [x] Runtime root endpoint check succeeded from container (`200`, version observed).
- [x] Runtime health endpoint check succeeded from container (`200`).
- [x] Consul KV read evidence for catalog prefix succeeded (`200`).
- [x] Vault read evidence succeeded (`200`).
- [x] Discovery passing evidence succeeded.

## Validation / Verification Evidence (2026-04-14 UTC)
- `GET http://localhost:5267/` from inside `catalog-service` container: `200`.
- `GET http://localhost:5267/health` from inside `catalog-service` container: `200`.
- Consul KV for `nikplus/online-shop/prd/catalog-service`: `200` (30 keys observed after provisioning).
- Vault read for `kv/data/nikplus/online-shop/prd/catalog-service`: `200`.
- Discovery passing query for `catalog-service`: `200` with `count=1`.
- Canonical discovery identifiers:
  - `ServiceID=nikplus-prd-online-shop-catalog-service-5267`
  - `CheckID=service:nikplus-prd-online-shop-catalog-service-5267`
  - `Check.Name=catalog-service-health`
- Consul base-url key audit under catalog prefix:
  - remaining `base-url/baseurl` keys: `0` (after removing `product-media-public-base-url` from Consul app-config).

## Change Log
- 2026-04-14: Initial CatalogService-specific runtime migration checklist with repository migration updates and runtime evidence snapshot.
- 2026-04-14: Runtime provisioning completed on server (Consul/Vault/discovery) and checklist evidence updated to passing.

## Status Summary
- Repository migration implementation: complete
- Runtime operational verification: complete (pipeline-run gate and local build in this run remain pending)
