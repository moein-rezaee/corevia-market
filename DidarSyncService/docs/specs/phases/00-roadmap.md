[فارسی](./00-roadmap.fa.md) | [English](./00-roadmap.md)

# DidarSyncService Implementation Roadmap

This roadmap supports phased implementation. Each phase must fit in an independent context and must finish with matching OpenSpect updates.

## Current Status Summary - 2026-05-31

- Phases 01 through 09 are implemented and their documentation is updated, but most phases still lack dedicated service-level automated tests and some phases lack recorded executable build evidence.
- Phase 10 is not complete. The Phase 12 Didar smoke tool covers part of Didar E2E verification, but full product/order end-to-end smoke with both Sepidar and Didar remains.
- Correction Phase 11 is implemented for Didar API technical shape: `apikey` auth, `Response` envelope, `From`/`Limit` paging, and configurable product/deal endpoints.
- Correction Phase 11 has minimum unit tests for request builder, envelope parser, product array `Response`, order-source paging, `deal-get`/manual retry, and product lookup/create/update; `DidarSyncService.Infrastructure.Didar.Tests` passes 11 tests.
- Correction Phase 11 is not final for order mapping because real deal criteria/status and line/customer/address fields must be finalized from Phase 12/10 samples with data.
- Correction Phase 12 live ran `product-search`, `deal-search`, `product-categories`, and `product-save` with HTTP 200 and stored sanitized outputs; `deal-get` still depends on a test deal id.

## Phase 01 - Service Scaffold

Status: Completed - 2026-05-28

### Goal

Create the service skeleton and composition root without business logic.

### Deliverables

- Projects: `DidarSyncService.Api`, `Application`, `Domain`, `Infrastructure`, `Infrastructure.Sepidar`, and `Infrastructure.Didar`.
- `Program.cs` with logging, Swagger, auth placeholder, health, and base DI.
- `appsettings.json` with `DidarSync`, `DidarSyncDb`, `SepidarSync`, `DidarApi`, `ServiceAuth`, and `EventBus`.
- `Dockerfile` and compose/build-tooling entry when needed.
- Projects added to `Corevia.sln`.
- Build or minimum compile verification.

### Spec Update

- `contracts.md`: final DI and config contract.
- `changelog.md`: phase completion entry.

### Done

- Service starts and `GET /v1/api/health` responds.
- Swagger opens with title `DidarSyncService API`.

## Phase 02 - Domain And Persistence

Status: Completed - 2026-05-28

### Goal

Define domain models, enums, repository ports, and database schema.

### Deliverables

- Entities: `ProductSnapshot`, `ProductProjection`, `ProductSyncHistory`, `OrderSyncHistory`, `WebhookHistory`, `SyncOutbox`, and `SyncCursor`.
- Status enums for product, order, outbox, snapshot, and webhook.
- `DidarSyncDbContext` with schema `didar`, registered in DI.
- Initial migration `20260528000001_InitialDidarPersistence`.
- Core repositories for snapshot, projection, product/order history, webhook, outbox, and cursor.
- Dedicated test infrastructure is not yet present; constraints are defined in EF model/migration.

### Spec Update

- `contracts.md`: schema, unique keys, history fields.
- `acceptance.md`: persistence criteria.
- `changelog.md`: completion entry.

### Done

- Migration exists and DbContext initializes.
- Constraints prevent duplicate product projection and duplicate successful order.
- Executable build/migration verification for this phase was not run at user request.

## Phase 03 - Sepidar Product Source And Snapshot

Status: Completed - 2026-05-28

### Goal

Read Sepidar products, map them to core model, and build snapshot/projection.

### Deliverables

- `ISepidarProductSource` for full snapshot, batch, and single-product paths.
- Sepidar DTOs only in `Infrastructure.Sepidar`.
- Sepidar mapper to `DidarProductSyncInput` with raw payload/version hash.
- `IProductSnapshotBuilder` and `ProductSnapshotBuilder`.
- Manual `POST /v1/api/products/sync/snapshot`.
- Duplicate code validation in snapshot builder.

### Spec Update

- `contracts.md`: Sepidar source, mapping, and snapshot endpoint contract.
- `acceptance.md`: Phase 03 snapshot scenarios.
- `changelog.md`: completion entry.

### Done

- Successful snapshot becomes active.
- Fetch failure or duplicate code marks snapshot `Failed`.
- No attribute/variation logic is introduced.
- Executable build verification was not run at user request.

## Phase 04 - Didar Product Gateway And Normal Product Sync

Status: Completed - 2026-05-28

### Goal

Upsert snapshotted products into Didar with idempotency by code/SKU.

### Deliverables

- `IDidarProductGateway`.
- Didar client with configurable auth, retry, and rate-limit.
- Product orchestrator for `Normal` sync only.
- `POST /v1/api/products/sync/run` and `POST /v1/api/products/sync/{code}`.
- `ProductSyncHistory` for create/update/skip/fail.
- Dedicated automated tests were not added in the original phase.

### Spec Update

- `contracts.md`: Didar gateway, product orchestrator, and sync endpoints.
- `acceptance.md`: Phase 04 product sync scenarios.
- `changelog.md`: completion entry.

### Done

- New product is created and existing product is updated.
- Re-running product sync does not create duplicates.
- Skips and failures have history.
- Executable build verification was not run at user request.

## Phase 05 - Didar Order Source

Status: Completed - 2026-05-28

### Goal

Fetch new and retryable orders from Didar and map them to core model.

### Deliverables

- `IDidarOrderSource`.
- Core order model `DidarOrderSyncInput` plus customer, address, and line.
- Didar DTOs only in `Infrastructure.Didar`.
- Paged Didar adapter from configurable endpoint to core model.
- `SyncCursor` support with configurable `DidarApi:OrderCursorName`.
- Allowed status filtering with `DidarApi:AllowedOrderStatuses`.
- Fetch by id for future retry/manual paths.
- Automated paging/cursor/status tests were not added in the original phase.

### Spec Update

- `contracts.md`: order source and cursor contract.
- `acceptance.md`: order fetch scenarios.
- `changelog.md`: completion entry.

### Done

- New orders after cursor are fetched.
- Orders outside allowed status are not processed.
- Executable build verification was not run at user request.

## Phase 06 - Sepidar Order Dispatcher

Status: Completed - 2026-05-28

### Goal

Create Sepidar order/invoice from a Didar order.

### Deliverables

- `ISepidarOrderDispatcher`.
- `SepidarOrderDispatchResult` and `SepidarOrderDispatchMappingException`.
- Sepidar dispatcher resolves customers by phone/email, optionally creates customers, and produces `NotMapped`-ready errors when no mapping exists.
- Order SKUs resolve through `ISepidarProductSource.FetchProductByCodeAsync`.
- Currency, sale type, stock, customer/quotation endpoints, and customer-create policy are configurable under `SepidarSync`.
- Sepidar quotation create uses configurable endpoint and converts provider ids to business ids.
- Automated success, missing SKU, customer mapping failure, and upstream failure tests are still missing.

### Spec Update

- `contracts.md`: Sepidar order dispatch contract.
- `acceptance.md`: order creation scenarios.
- `changelog.md`: completion entry.

### Done

- Valid order is created in Sepidar.
- Invalid order becomes `NotMapped` and successful duplicate is not created.
- Successful duplicate prevention is enforced by Phase 07 orchestrator and history unique constraint.
- Executable build verification was not run at user request.

## Phase 07 - Continuous Order Sync Job

Status: Completed - 2026-05-28

### Goal

Continuously sync Didar orders into Sepidar with retry.

### Deliverables

- `IDidarOrderSyncOrchestrator`.
- `DidarOrderSyncOrchestrator` processes new orders and retry candidates with one batch id.
- `DidarOrderSyncJob` through `DataSyncExtension`, controlled by `DidarSync:Jobs:EnableOrderSyncJob`.
- Product sync gate based on active product snapshot and `DidarSync:OrderSync:RequireActiveProductSnapshot`.
- Retry candidates read from `OrderSyncHistory` up to `DidarSync:OrderSync:RetryCount`.
- Manual `POST /v1/api/orders/sync/run` and `POST /v1/api/orders/sync/{didarOrderId}`.
- `DidarSync:OrderSync` and `DataSync:Jobs:DidarOrderSync` settings.
- Dedicated automated tests for order job/orchestrator are still missing.

### Spec Update

- `overview.md`: final order flow and Phase 07 behavior.
- `contracts.md`: order orchestrator/job, retry, and endpoints.
- `acceptance.md`: order job scenarios.
- `changelog.md`: completion entry.

### Done

- New and failed/incomplete orders are checked every cycle.
- Success/skipped/notmapped/failed history is recorded correctly.
- Successful duplicates are not created in Sepidar.
- Executable build verification was not run at user request.

## Phase 08 - Outbox And Webhook/Event Fallback

Status: Completed - 2026-05-28

### Goal

Support reliable retry and defer early events.

### Deliverables

- Outbox repository supports list, due fetch, lock, success/fail, and manual retry.
- `DidarSyncOutboxHostedService` controlled by `DidarSync:Outbox:Enabled`.
- Retry seeding from latest failed product histories and retryable order histories.
- Product/order outbox defers until initial product sync marker exists.
- When continuous order job is enabled, order outbox does not process orders to avoid two retry engines.
- No new webhook/event controller was added because no confirmed inbound provider contract exists.
- `GET /v1/api/outbox` and `POST /v1/api/outbox/{id}/retry`.

### Spec Update

- `overview.md`: outbox and Phase 08 defer behavior.
- `contracts.md`: outbox item types, hosted processor, retry policy, and endpoints.
- `acceptance.md`: outbox scenarios.
- `changelog.md`: completion entry.

### Done

- Retryable failures are executed again.
- Work received before the initial marker is not lost.
- Executable build verification was not run at user request.

## Phase 09 - Runtime Hardening

Status: Completed - 2026-05-28

### Goal

Align the service with runtime rules used by existing services.

### Deliverables

- Database retry-until-ready through `DidarSyncStartupDependencyInitializer`.
- Database initializer applies pending migrations before continuing startup and retries connection failures with configurable delay.
- `JwtSecurityExtension` in composition root with separate `DidarSyncRead` and `DidarSyncWrite` policies.
- `ServiceAuthExtension` for internal Sepidar upstream and named `SepidarSync` `HttpClient`.
- `MessagingExtension`, `EventBusExtension`, and `AddServiceEventAuth` in composition root; runtime remains non-blocking with `EventBus:Enabled=false`.
- Periodic `DidarSyncRetentionCleanupHostedService` for history/outbox/webhook.
- `DidarSync:Startup`, `DidarSync:Cleanup`, `Jwt`, `Messaging`, and supplemental `ServiceAuth` settings.
- Structured startup and cleanup logging; dedicated metric exporter is not added yet.

### Spec Update

- `overview.md`: Phase 09 runtime behavior.
- `contracts.md`: security, startup, ServiceAuth/EventBus, and cleanup contracts.
- `acceptance.md`: runtime hardening criteria.
- `changelog.md`: completion entry.

### Done

- Service does not continue startup before database readiness.
- Write endpoints accept only write scope; outbox list accepts read/write scope.
- Internal Sepidar upstream uses ServiceAuth.
- Cleanup runs according to configurable retention.
- Executable build verification was not run at user request.

## Phase 10 - End-To-End Integration

Status: Not Completed - blocked by live Didar sandbox/API key and final Sepidar environment verification

### Goal

Stabilize real Sepidar and Didar contracts, run end-to-end scenarios, and prepare rollout.

### Deliverables

- E2E/smoke script for full Sepidar-to-Didar product sync.
- E2E/smoke script for full Didar-to-Sepidar order sync.
- Minimum Didar helper/parser/paging/product gateway unit tests exist and `DidarSyncService.Infrastructure.Didar.Tests` passes 11 tests.
- Live Didar smoke with real `DIDAR_API_BASE_URL` and `DIDAR_API_KEY` has recorded sanitized product and deal search responses; `deal-get` remains.
- Final deal/line/customer/address field mapping from Didar sandbox samples.
- Real/test environment verification of Sepidar customer/quotation create endpoints and payloads.
- Final environment config docs for secrets/env keys, endpoints, Didar statuses/markers, and Sepidar settings.
- Rollout/rollback playbook, including requirement that overlapping official Didar-Sepidar write paths are disabled.
- Retention, rate limit, batch size, and retry policy review after real smoke.

### Spec Update

- All OpenSpect files must align with final real behavior.
- `changelog.md`: rollout-ready version entry.

### Done

- Sepidar product creates/updates in Didar and sanitized response is stored.
- Didar order/deal creates a Sepidar order and sanitized dispatch response is stored.
- Rerun does not duplicate products or Sepidar orders/invoices.
- Final Didar and Sepidar mapping is recorded in `contracts.md`.
- Rollout/rollback is executable and environment dependencies are documented.

## Correction Roadmap - Didar API Alignment

After reviewing public Didar docs, phases 04 and 05 were found to depend on generic REST assumptions that did not match Didar's documented contract. The independent correction roadmap is recorded in:

- `docs/specs/phases/11-didar-api-alignment-roadmap.md`

Current correction status:

- Phase 11: technical implementation and unit tests are complete, but final order mapping still depends on a populated deal sample.
- Phase 12: live smoke completed for product search/categories/save and deal search; `deal-get` is still pending.

## Correction Phase 13 - Sync Correctness And Runtime Migration

Status: In Progress - Problems 01, 02, 04, and 05 implemented; Problem 03 local wiring, provider provisioning/read-back, and version/env updates completed; final runtime migration sign-off remains blocked by deployed service discovery/health evidence.

The corrective OpenSpec is recorded in:

- `docs/specs/phases/13-sync-correctness-and-runtime-migration.md`

Current focus:

- Cursor safety is implemented by limiting new-order fetches to the remaining processable capacity.
- Product initial sync and scheduled snapshot jobs are implemented and aligned with the `WooSyncService` pattern.
- Problem 03 implementation work completed by wiring `ServiceDiscoveryExtension`, moving/provisioning non-sensitive Identity/Sepidar discovery consumer config under `ServiceDiscovery:Services`, preserving `IDENTITY_BASE_URL` and `SEPIDAR_BASE_URL` compatibility fallbacks, verifying Consul config read and Vault secret read with HTTP `200`, and synchronizing service/env version `0.1.8`.
- Runtime migration cannot be marked fully complete until the deployed service verifies merged `IConfiguration`, has a passing Consul service-discovery check, and a config/secret-dependent smoke endpoint succeeds.
- Didar order readiness filtering is production-safe for status mode; final real stage/custom-marker mapping still depends on a populated Didar deal sample.
- Shared customer lookup failure semantics are implemented in `OrderService` and the direct Didar Sepidar dispatcher; lookup misses can create customers, while provider/create failures fail the order path for retry.
