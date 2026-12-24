[فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# BasketService Runtime Migration Checklist

## Purpose
Track BasketService runtime migration against centralized runtime contracts and capture objective verification evidence.

## Configuration
- Service: `BasketService`
- Consul prefix: `nikplus/online-shop/prd/basket-service`
- Vault secret path: `nikplus/online-shop/prd/basket-service`
- Discovery service name: `basket-service`
- Health endpoint: `/health`

## Runtime Migration Checklist Status

## 1) Cleanup and Classification
- [x] Reviewed `appsettings.json`, real `.env`, `docker-compose.yml`, `Program.cs`, and option classes.
- [x] Removed/avoided duplicate runtime keys between local config and centralized providers.
- [x] Classified runtime values:
  - [x] non-sensitive config -> Consul
  - [x] secrets -> Vault
  - [x] discovery metadata -> Consul service discovery registration

## 2) Migration and Standardization
- [x] Startup bootstrap uses `AddConfigLoaderExtension(...)` before config-dependent registrations.
- [x] Discovery consumers are configured under `ServiceDiscovery:Services` (`Identity`, `Catalog`, `Customer`, `Order`, `Payment`).
- [x] Internal dependency direct `BaseUrl` defaults were removed from `appsettings.json`.
- [x] Compatibility fallbacks remain in `.env` only (`CATALOG_BASE_URL`, `CUSTOMER_BASE_URL`, `ORDER_BASE_URL`, `PAYMENT_BASE_URL`, `IDENTITY_BASE_URL`).
- [x] Basket infrastructure uses shared `ResolveBaseUrlOrThrow` (no local resolver helper).

## 3) Code and Project Wiring
- [x] Added missing `ServiceDiscoveryExtension` project references in Basket API/Infrastructure.
- [x] Version bump synchronized (`BASKET_APP_VERSION=1.1.49` and `BasketService.Api.csproj` version `1.1.49`).

## 4) Runtime Host Sync
- [x] Deployed Basket `.env` files have valid centralized provider keys/tokens.
- [x] Consul app-config under basket prefix is fully synchronized (including `Swagger` subtree and discovery consumer subtree).
- [x] Vault secret path is synchronized with Basket runtime secret inventory (excluding discovery-managed dependency `*_BASE_URL` keys).
- [ ] Basket discovery registration exists with canonical identifiers and passing health checks.
  - blocked: currently available deployed image tag (`1.1.47`) crashes during startup and cannot provide healthy `/health`; newer tag with updated startup wiring is not available in registry yet.

## 5) Tests and Evidence
- [ ] Local build executed in this run.
  - skipped by request.
- [ ] Real smoke test executed against config/secret-dependent endpoint.
  - not executed in this run.
- [x] Objective evidence captured for Consul read under service prefix.
- [x] Objective evidence captured for Vault read (`200`) for service secret path.
- [ ] Objective evidence captured for discovery `passing` state.
  - blocked by runtime image availability issue (service restart loop on `1.1.47`).

## Status Summary
- Migration implementation status (repository scope): in progress
- Operational migration verification status (runtime evidence scope): blocked (awaiting deployable Basket image with discovery registration wiring).
