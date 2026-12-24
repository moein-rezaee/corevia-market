[فارسی](./acceptance.fa.md) | [English](./acceptance.md)

# DidarSyncService Acceptance Spec

## Current Implementation Status - 2026-06-02

- Phases 01 through 09 are implemented in code, and the acceptance criteria in this file define expected behavior for those phases.
- Dedicated automated tests are still missing for many persistence and outbox scenarios; minimum helper/parser/paging, product lookup/create/update, Didar `deal-get` order tests, Correction Phase 13 product job/scheduler tests, and Didar customer lookup failure tests exist. On 2026-06-02, `DidarSyncService.Infrastructure.Didar.Tests` passed 17 tests, `DidarSyncService.Infrastructure.Tests` passed 10 tests, and the related `OrderService.Infrastructure.Tests` customer resolver coverage passed 2 tests.
- Phase 10 end-to-end is not Done and must not be treated as rollout-ready until live Didar and Sepidar verification is complete.
- Correction Phase 11 is implemented for auth/envelope/paging/endpoint shape; the parser is covered against live-style product array `Response` and deal `Response.List/TotalCount`.
- Correction Phase 12 ran product/deal read-only smoke and controlled product write smoke with a real API key; `deal-get` still depends on a test deal id.
- Correction Phase 13 is open and blocks rollout until final Didar readiness mapping and completed runtime migration evidence are verified. Cursor safety, automatic product job parity, production status readiness safety, and customer lookup failure semantics are implemented with targeted coverage.
- Problem 03 runtime migration has partial evidence: Consul config read and Vault secret read returned HTTP `200`, and Identity/Sepidar discovery consumer keys are provisioned; rollout remains blocked until DidarSyncService has a passing Consul discovery check and a config/secret-dependent smoke endpoint succeeds.

## Architecture Acceptance

- The packaged Windows executable uses Windows Service lifetime and starts successfully when registered through the bootstrap installer.
- When Vault returns `ORDER_BASE_URL`, the centralized value has precedence over the packaged `.env` compatibility fallback.
- The service is split into `Api`, `Application`, `Domain`, `Infrastructure`, `Infrastructure.Sepidar`, and `Infrastructure.Didar` projects and is registered in the solution.
- No Didar- or Sepidar-specific DTO is used in Domain/Application.
- General service DI registers DbContext, repositories, jobs, and core orchestrators.
- Sepidar DI registers only Sepidar sources/dispatchers and clients.
- Didar DI registers only Didar sources/gateways and clients.
- Product sync implements only `Normal`; no attribute-based option or class is added.

## Persistence Acceptance

- `DidarSyncDbContext` maps persistence tables under schema `didar`.
- Only one active `ProductSnapshot` is allowed per provider.
- Non-deleted `ProductProjection` rows cannot duplicate `(SnapshotId, ProviderProductCode)`.
- `OrderSyncHistory` rows with status `Success` cannot duplicate the same `DidarOrderId`.
- Snapshot, projection, product history, order history, webhook, outbox, and cursor repositories are registered in general DI.
- `SyncCursor.Name` and `SyncOutbox(Type, Key)` are unique.

## Product Sync Acceptance

- Product snapshots are built from Sepidar and stored in `ProductSnapshot`/`ProductProjection`.
- Successful snapshots archive the previous active snapshot and soft-delete previous projections.
- Snapshot failure marks the current snapshot as `Failed` and does not hide the error.
- Sepidar full-fetch is paged and continues until `TotalCount` or a partial page is reached.
- Sepidar DTOs are used only in `Infrastructure.Sepidar`; core output is `DidarProductSyncInput`.
- The Sepidar mapper fills price, stock, image, category, unit, raw payload, and version hash.
- `POST /v1/api/products/sync/snapshot` builds a new snapshot and returns snapshot status.
- Product sync reads from the active projection page by page.
- Inactive products, missing code, invalid price, or non-positive stock are recorded as `Skipped` according to policy.
- New products are created in Didar.
- Existing Didar products with the same code are updated.
- Duplicate source Sepidar product codes fail snapshot validation.
- Every final product result is recorded in `ProductSyncHistory`.
- Re-running product sync does not create duplicate Didar products.
- `POST /v1/api/products/sync/run` processes the active snapshot with one batch id and returns create/update/fail/skip counters.
- `POST /v1/api/products/sync/{code}` processes only the active projection for that code and returns `404` when no active projection exists.
- When startup initial sync is enabled, the service builds a CatalogService-backed product snapshot, syncs active projections to Didar once, and records a durable initial-sync marker.
- Startup initial sync does not run again after a completed initial product sync marker exists in `ProductSyncHistory`.
- When scheduled product snapshot is enabled, the service runs snapshot/product sync at the configured local time and time zone.
- When startup initial sync and scheduled product snapshot are disabled, no automatic product sync runs, while manual endpoints still work.
- CatalogService array or paged envelope responses are parsed without throwing and produce product sync inputs.
- Product snapshot reads go through `CatalogService` and must not use direct Sepidar API URLs.
- Product-by-code lookup uses the CatalogService route `v1/api/Product/ByCode/{code}`.
- Didar product requests send `apikey` only in query string.
- Didar product lookup uses official search with `From`/`Limit`/`Criteria` and reads `Response.List` or supported live response shapes.
- Didar product create/update sends only the official `Product` write fields and does not send local metadata as `Product.Fields`, preventing HTTP `400` from unsupported metadata payloads.
- Didar gateway respects retry for `429`/`5xx` and configured rate limit.

## Order Sync Acceptance

- Didar source reads approved invoices page by page from the configurable invoice search endpoint.
- Didar invoice requests send `apikey` only in query string.
- Invoice search uses `From`/`Limit`/`Criteria`; parser uses `Response.List` and `Response.TotalCount` for paging.
- Didar order DTOs are used only in `Infrastructure.Didar`; core output is `DidarOrderSyncInput`.
- Didar mapper fills invoice id, optional deal id, approved status, customer, address, amounts, lines, and raw payload in the core model.
- Didar invoice search sends empty provider `Criteria`; approved invoice statuses and cursor filtering are applied after the provider response.
- Didar invoice parsing accepts PascalCase and nested product/customer/address fields needed by live Didar response shapes.
- Invoices outside `DidarApi:ApprovedInvoiceStatuses` are filtered out by the source.
- With no approved invoice statuses and `DidarApi:AllowAllOrderStatuses=false`, invoice fetch returns no orders and does not advance `SyncCursor`.
- Production startup fails fast when `DidarApi:ApprovedInvoiceStatuses` is empty or `DidarApi:AllowAllOrderStatuses=true`.
- When `changedAfter` is absent, new-invoice fetches are limited to the remaining processable capacity and `SyncCursor` advances only after each fetched invoice reaches `Success` or `Skipped`, so fetched-but-failed invoices cannot be skipped.
- With 250 new orders and `DidarSync:OrderSync:MaxOrdersPerRun=100`, three job iterations process all 250 without cursor gaps.
- Retry/manual reads by id do not advance the cursor.
- Fetch by id for retry/manual paths does not change the cursor.
- The order job waits for an active completed product snapshot unless the gate is disabled.
- The order job processes both new Didar orders and retry candidates.
- After a completed initial product sync batch with no failed product rows, the order job can dispatch approved Didar invoices through authenticated `OrderService` HTTP so `OrderService` performs the Sepidar write.
- The `didarsync-service` M2M client includes `order.write`, and DidarSync requests `catalog.read order.write` for service-authenticated CatalogService and OrderService calls.
- `DidarOrderSyncJob` is registered through `DataSyncExtension` as `DidarOrderSync`.
- `DidarSync:Jobs:EnableOrderSyncJob=false` prevents order job execution.
- When `DidarSync:OrderSync:RequireActiveProductSnapshot=true`, the job and single-order endpoint do not dispatch without an active product snapshot.
- Retry candidates are processed only up to `DidarSync:OrderSync:RetryCount`.
- New Didar invoice fetches are capped to the remaining `MaxOrdersPerRun` capacity after retry candidates, and the cursor advances only over invoices that finished with `Success` or `Skipped`.
- Direct Sepidar order dispatch is disabled in DidarSyncService.
- DidarSyncService dispatches orders to `OrderService` using deterministic `BasketId` idempotency based on the Didar invoice id.
- DidarSyncService does not read direct Sepidar order/customer/quotation endpoints or direct Sepidar secrets.
- Transient Didar/CatalogService failures are recorded as `Failed` with retryable information.
- Every order attempt is recorded in `OrderSyncHistory`.
- Manual `POST /v1/api/orders/sync/run` returns success/fail/skip/notmapped counters.
- Manual `POST /v1/api/orders/sync/{didarOrderId}` fetches and processes one order without advancing the cursor.

## Outbox Acceptance

- The outbox processor runs only when `DidarSync:Outbox:Enabled=true`.
- Latest failed product histories are seeded as `ProductSyncByCode` up to `DidarSync:ProductSync:RetryCount`.
- Latest retryable order histories are seeded as `OrderSyncByDidarOrderId` up to `DidarSync:OrderSync:RetryCount`.
- When `DidarSync:Jobs:EnableOrderSyncJob=true`, order outbox is not processed and order retry is handled by the continuous job.
- Product/order outbox work is deferred until the initial product sync marker exists.
- Initial sync marker detection accepts the latest initial product batch only when it has final `Created`, `Updated`, or `Skipped` rows and no `Pending`, `Processing`, or `Failed` rows.
- The processor locks each due item before execution.
- Outbox failures are stored as `Failed` with error, stack trace, and `NextAttemptAt` using exponential backoff.
- Outbox success is stored as `Succeeded` with `CompletedAt`.
- `GET /v1/api/outbox` returns items with optional status and limit filters.
- `POST /v1/api/outbox/{id}/retry` resets an item to `Pending` and clears lock/completed state.
- Lack of a confirmed inbound webhook/event contract must not add guessed provider-specific endpoints.

## Runtime Acceptance

- Docker build uses the internal Nexus Docker registry for .NET base images through `DOCKER_REGISTRY`.
- Docker restore uses the internal Nexus NuGet source through `NuGet.config` and the `NUGET_SOURCE` build arg.
- Docker Compose passes `DOCKER_REGISTRY` and `NUGET_SOURCE` build args and maps DidarSyncService on port `5276`.
- Startup remains in retry while the database is unavailable and continues after DB readiness.
- Temporary event bus or broker failure does not terminate the process.
- Outbox retries retryable product and order failures.
- Operational endpoints are protected by JWT and service-specific read/write policies.
- Product/order/outbox write endpoints require scope `didarsync.write` or role `SuperAdmin`.
- Outbox read accepts scope `didarsync.read`, scope `didarsync.write`, or role `SuperAdmin`.
- Internal Sepidar `HttpClient` uses `ServiceAuthExtension.AddServiceAuth` for M2M token injection.
- EventBus and event-token validation bridge are registered in composition root and do not become hard broker dependencies while event consumption is disabled.
- Periodic cleanup removes old product history, non-success order history, webhook history, and successful outbox rows according to `DidarSync:Cleanup`.
- Cleanup does not remove successful order rows, preserving Sepidar duplicate prevention.
- Swagger is enabled with title `DidarSyncService API`.
- Health endpoint returns basic service status without auth.
- Production startup fails fast or disables order dispatch with a clear non-sensitive message when no Didar order readiness filter is configured.
- Runtime migration is accepted only with successful Consul key read under the active DidarSync prefix, Vault read with status `200`, merged `IConfiguration` verification, passing Consul service-discovery check, and one config/secret-dependent smoke endpoint.
- If real Consul/Vault/discovery access is unavailable, migration remains `Blocked/Incomplete` and local runtime values required to run the service are not removed.

## Documentation Acceptance

- Every implementation phase updates `changelog.md`.
- When a new contract is discovered, `contracts.md` is updated before merging that phase.
- Runtime behavior changes update `overview.md` and `acceptance.md` together.
- The matching checklist in `phases/00-roadmap.md` is updated.
- Correction Phase 13 updates must keep `overview.md`, `contracts.md`, `acceptance.md`, `changelog.md`, README, and their Persian pairs synchronized.

## Didar Sandbox Verification Acceptance

- Didar smoke runner reads the API key only from env and never stores the secret in repo or output.
- Read-only product smoke calls `ProductSearchEndpoint` with `From`/`Limit`/`Criteria` and stores sanitized response.
- Read-only invoice smoke calls `InvoiceSearchEndpoint` with `From`/`Limit`/`Criteria` and stores a sanitized approved-invoice response before production rollout.
- The 2026-05-30 read-only run for `product-search` and `deal-search` returned HTTP 200.
- Deal read by id runs only when `DIDAR_SMOKE_DEAL_ID` is configured.
- Product write smoke runs only when `DIDAR_SMOKE_ENABLE_WRITE=true`.
- The 2026-05-30 write run for `product-save` used official `Product` payload, valid `ProductCategoryId`, and returned HTTP 200.
- Smoke outputs are stored under `docs/specs/integration-samples/` as `.sanitized.json`.
- Summary output is stored without query string and without API key.
- Missing required env or network/API failure produces sanitized output and non-zero exit code without leaking secrets.

## End-To-End Rollout Acceptance

- Live Didar product search and invoice search with real API key must succeed and sanitized responses must be stored in `docs/specs/integration-samples/`; existing deal-search samples are historical discovery evidence only.
- Final field mapping for product, deal/order, customer, address, line item, amounts, and status/marker is extracted from sandbox samples and recorded in `contracts.md`.
- Full Sepidar-to-Didar product sync creates/updates at least one test product without duplication.
- Full Didar-to-Sepidar order sync dispatches at least one test order/deal successfully and rerun does not duplicate it.
- Final environment settings include endpoints, secrets/env keys, rate limit, batch size, retention, Didar status/marker, and Sepidar policies.
- Parallel official Didar-Sepidar write paths for the same tenant/company and order scope are disabled or separated.
- Cleanup removes eligible rows older than 24 hours in bounded batches and SQL Server uses `SIMPLE` recovery only for the DidarSync database.
- Cleanup removes inactive product snapshots and their projections after 24 hours without deleting the active snapshot.

## Last Updated

- 2026-06-02
