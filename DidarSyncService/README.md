[فارسی](./README.fa.md) | [English](./README.md)

# DidarSyncService

> ⚠️ **DEPRECATED** — DidarSyncService is superseded by the Didar provider in the `corevia-sync` repository. Do not add new features here. This service will be removed from corevia-market in a future cleanup once corevia-sync fully takes over. See corevia-sync for the active implementation.
>
> (2026-09-18) It also has no build/deploy jobs in `.gitlab-ci.yml` and should not be relied on for production use. Do not add new CI/CD wiring for it without an explicit decision to un-deprecate.

Dedicated synchronization service between CatalogService-backed Sepidar data and Didar.

## Purpose

`DidarSyncService` owns the operational synchronization path from CatalogService-backed product data into Didar and Didar order orchestration for the configured tenant/company scope.

## Scope

- Product direction: CatalogService-backed Sepidar product data to Didar.
- Order direction: Didar to Sepidar.
- Product model: `Normal` only; attribute, parent/child, variation, and term sync are out of scope.
- Rollout is blocked until Correction Phase 13 and Phase 10 end-to-end evidence are complete.

## Prerequisites

- PostgreSQL or the configured `DidarSyncDb` provider is reachable.
- CatalogService and Didar endpoint configuration is available.
- JWT, ServiceAuth, Consul, and Vault bootstrap values are available for the target environment.
- Overlapping official Didar-Sepidar write paths are disabled or separated by marker/data domain.

## Responsibilities

- Read products from CatalogService and upsert them into Didar.
- Read orders/deals from Didar and dispatch them to `OrderService`; direct Sepidar order/invoice creation by DidarSyncService is disabled.
- Maintain CatalogService product snapshots/projections so product sync is complete and resumable.
- Run product sync only as `Normal`; attribute, parent/child, and variation logic is intentionally excluded.
- Run the periodic order job through `DataSyncExtension` and expose manual order endpoints.
- Store product, order, webhook/event, and outbox history for retry and audit.
- Harden runtime behavior with database startup retry, JWT policy, ServiceAuth for internal upstream calls, and retention cleanup.
- Keep core orchestration separate from external adapters.
- Use ServiceAuth for internal CatalogService communication.
- Use Didar-specific authentication only inside the Didar adapter.

## OpenSpect

- [OpenSpect Guide](./docs/specs/README.md)
- [Overview](./docs/specs/overview.md)
- [Contracts](./docs/specs/contracts.md)
- [Acceptance](./docs/specs/acceptance.md)
- [Changelog](./docs/specs/changelog.md)
- [Phase Roadmap](./docs/specs/phases/00-roadmap.md)
- [Correction Phase 13 - Sync Correctness And Runtime Migration](./docs/specs/phases/13-sync-correctness-and-runtime-migration.md)

## Phased Implementation Rule

Each phase must fit in one implementation context: first only the files and contracts for that phase, then the tests for that phase, and finally the matching OpenSpect updates.

## Current Operational Endpoints

- `POST /v1/api/products/sync/snapshot`
- `POST /v1/api/products/sync/run`
- `POST /v1/api/products/sync/{code}`
- `POST /v1/api/orders/sync/run`
- `POST /v1/api/orders/sync/{didarOrderId}`
- `GET /v1/api/outbox`
- `POST /v1/api/outbox/{id}/retry`

## Configuration

- `JWT_SECRET` or `Jwt:Secret` is required for JWT.
- Runtime migration is not complete until Consul, Vault, and Consul service-discovery read-back evidence exists for this service.
- Local `.env` values are bootstrap and compatibility fallbacks during migration; secrets must move to Vault only after provider verification succeeds.
- `DidarSync:Startup:RetryDelaySeconds` controls database startup retry delay.
- `DidarSync:Cleanup:*` controls retention for history/outbox/webhook data.
- `DidarApi:ProductCategoriesEndpoint` is used to read Didar product categories.
- `DidarApi:DefaultProductCategoryId` is the default Didar category for product writes.
- `DidarApi:InvoiceSearchEndpoint` and `DidarApi:InvoiceGetEndpoint` are the source endpoints for approved Didar invoices that become Sepidar orders.
- `DidarApi:ApprovedInvoiceStatuses` must define the production approved invoice statuses before order dispatch. Deal status is not a valid readiness signal. `DidarApi:AllowAllOrderStatuses=true` is only for controlled non-production tests and is rejected in production.
- `ServiceAuth:*` is used for internal service calls such as Identity, CatalogService, and OrderService.
- `ServiceAuth:Scope` must include `catalog.read order.write` so CatalogService product reads and OrderService order writes are both authorized.
- `ServiceDiscovery:Services:Identity` and `ServiceDiscovery:Services:Order` are the primary runtime targets for internal calls; `IDENTITY_BASE_URL` and `ORDER_BASE_URL` remain compatibility fallbacks.
- `CATALOG_BASE_URL` is the compatibility fallback for product reads from CatalogService.
- `SEPIDAR_BASE_URL`, direct Sepidar credentials, and direct Sepidar API endpoints are not valid DidarSyncService runtime settings.

## Current Correction Status

- Correction Phase 13 is open and must be completed before rollout.
- Didar invoice cursor safety, automatic product startup/schedule jobs, and production-safe approved-invoice validation are implemented with targeted coverage; order cursor checkpoints now move only after fetched approved invoices finish with `Success` or `Skipped`.
- Runtime config/secret read-back after cleanup confirmed Consul `CatalogSync:*` and `ProductSourceProvider=CatalogService`, and confirmed direct Sepidar/Didar-Sepidar portal keys are absent from the DidarSync Vault path.

## Run / Usage

- Service compose file: `DidarSyncService/docker-compose.yml`.
- Run from repository root: `docker compose -f DidarSyncService/docker-compose.yml up -d --build didarsyncservice`.
- The service listens on container port `5276` and can be checked from the host at `http://localhost:5276/health`.

## Validation / Verification

- Run `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` for current Didar adapter coverage.
- Run `scripts/docs/audit.sh` after documentation changes.
- Runtime migration completion requires Consul read, Vault read with status `200`, passing Consul discovery check, merged `IConfiguration` verification, and one config/secret-dependent smoke endpoint.

## Troubleshooting

- If orders appear skipped, compare `didar.SyncCursor` with `Success`/`Skipped` rows in `didar.OrderSyncHistory` and verify the source invoice status is included in `DidarApi:ApprovedInvoiceStatuses`.
- If product outbox work is idle, verify failed `ProductSyncHistory` rows, retry count, and due `SyncOutbox` items; order outbox still waits for the durable initial product sync marker.
- If runtime config does not load, verify `AddConfigLoaderExtension(...)` runs before options binding and check provider prefix/path without logging secrets.

## Change Log

- 2026-06-02: Fixed Didar product write payloads, exact-matched Didar product lookup, normalized UnitPrice for Didar validation, gated background orders on completed initial product sync, routed order dispatch through OrderService, hardened initial-sync completion, and bumped service version to 0.1.18.
- 2026-06-03: Changed Didar order sync readiness from deal status to approved Didar invoices, fixed order checkpoint ownership, aligned service-auth scopes, and bumped service version to 0.1.23.
- 2026-06-04: Fixed product lookup/update and outbox replay so failed Didar product upserts retry without waiting for a completed initial product sync marker and bumped service version to 0.1.24.
- 2026-06-02: Implemented Correction Phase 13 Problem 05 customer lookup failure semantics and bumped service version to 0.1.8.
- 2026-06-02: Removed SepidarGateway dependency from DidarSync Sepidar runtime path and bumped service version to 0.1.10.
- 2026-06-01: Added ServiceDiscovery runtime wiring for Identity/Sepidar consumers, bumped service version to 0.1.6, and recorded partial Problem 03 evidence.
- 2026-05-31: README aligned with Correction Phase 13 and documentation governance sections.

## Ownership

- Owner: DidarSyncService / Platform Engineering.
