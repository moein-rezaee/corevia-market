[فارسی](./overview.fa.md) | [English](./overview.md)

# DidarSyncService Overview Spec

> ⚠️ **DEPRECATED** — DidarSyncService is superseded by the Didar provider in the `corevia-sync` repository. Do not add new features here. This service will be removed from corevia-market in a future cleanup once corevia-sync fully takes over. See corevia-sync for the active implementation.

## Scope

- Service: `DidarSyncService`
- Product direction: `CatalogService(Sepidar-backed) -> Didar`
- Order direction: `Didar -> Sepidar`
- Product model: `Normal` only
- Integration role: complete independent implementation equivalent to Sepidar/Didar sync; it is not an add-on to the official Didar integration.
- Out of scope: attribute-based sync, parent/variation products, SKU grouping for attributes, and term/attribute creation in the destination.

## Service Responsibilities

- Orchestrate CatalogService-backed product sync into Didar.
- Orchestrate Didar order/deal sync into Sepidar.
- Build and maintain a CatalogService product snapshot/projection before upserting products into Didar.
- Run initial, scheduled, and event/outbox-driven product sync.
- Run continuous Didar order sync and retry failed or incomplete orders.
- Store the final history for every product and order sync attempt.
- Maintain an outbox for retrying transient failures and deferring work received before dependencies are ready.
- Protect operational endpoints with JWT and service-specific policies.
- Keep CatalogService/Sepidar-provider and Didar adapters in Infrastructure and prevent external DTOs from leaking into Domain/Application.

## Integration Ownership

- `DidarSyncService` fully owns synchronization between Sepidar and Didar.
- The official Didar-Sepidar integration must not run the same write paths for the same tenant/company and data scope.
- Products are only upserted from CatalogService into Didar; DidarSyncService must not call the Sepidar API directly.
- Orders/deals are only read from Didar. Direct Sepidar order/invoice creation by DidarSyncService is disabled; DidarSyncService dispatches orders to `OrderService`, and `OrderService` owns the Sepidar write.
- Preventing duplicate Sepidar orders is this service's responsibility through successful history, unique constraints, and idempotent payloads.
- If Didar's built-in Sepidar connection is enabled, its overlapping write paths must be disabled or separated by data domain/marker.

## Architecture Shape

- `DidarSyncService.Domain`: provider-independent entities, enums, and ports.
- `DidarSyncService.Application`: commands/queries, validation, contract-driven orchestration, and options.
- `DidarSyncService.Infrastructure`: DbContext, repositories, outbox, hosted jobs, and runtime startup guard.
- `DidarSyncService.Infrastructure.Sepidar`: Sepidar-provider adapter that reads products only through CatalogService and maps to core models.
- `DidarSyncService.Infrastructure.Didar`: Didar client/source/dispatcher and mapping to core models.
- `DidarSyncService.Api`: composition root, controllers, auth, Swagger, and health.

## Product Sync Flow

1. The CatalogService-backed product source fetches all eligible products page by page from `CatalogService`.
2. The provider source maps CatalogService DTOs into `DidarProductSyncInput`.
3. The snapshot builder creates a `ProductSnapshot` with status `Building`.
4. Active product projections are stored in `ProductProjection`.
5. The new snapshot becomes `Completed` and active; the previous snapshot is archived and previous projections are soft-deleted.
6. The product sync job reads from the active projection.
7. The product orchestrator looks up the destination by SKU/code and decides create versus update.
8. The Didar adapter creates or updates the product in Didar.
9. Product history is recorded with final status `Created`, `Updated`, `Skipped`, or `Failed`.

## Product Eligibility

- The product must be active.
- The product must have a stable code/SKU.
- Stock must be positive unless runtime policy allows out-of-stock catalog registration in Didar.
- Sale price must be valid and greater than zero unless the final integration contract removes price from Didar product mapping.
- Weight, unit, category, and image are optional unless a later mapping phase marks them as required.

## Phase 03 Snapshot Behavior

- Manual snapshot creation is available through `POST /v1/api/products/sync/snapshot`.
- Full product fetch uses `CatalogSync:ProductEndpoint` against `CatalogService`; single-product lookup uses `CatalogSync:ProductByCodeEndpointTemplate`.
- Sepidar mapping stores raw payload and raw version hash in the projection so later phases can detect source data changes.
- Duplicate source product codes are validation errors and fail the snapshot.
- `DidarInitialProductSyncJob` is registered through `DataSyncExtension`; when `DidarSync:Jobs:EnableInitialProductSyncOnStartup=true`, it builds a CatalogService-backed snapshot, syncs active projections to Didar, and skips future startup runs after `ProductSyncHistory` contains a completed initial-sync marker.
- `DidarProductSnapshotDailyHostedService` runs the same snapshot/full-sync flow once per configured local day when `DidarSync:Jobs:EnableProductSnapshotSchedule=true`.

## Order Sync Flow

1. The Didar order source fetches new orders/deals after the last successful cursor.
2. The order sync job combines new Didar records with retry candidates.
3. Each order maps to `DidarOrderSyncInput`.
4. The order dispatcher must not call Sepidar directly.
5. The order dispatcher posts to the authenticated internal `OrderService` create endpoint with a deterministic basket id derived from `DidarOrderId`.
6. Order history stores provider ids plus final request/response/error payloads.
7. Orders with final success are not processed again.

## Phase 07 Continuous Order Sync Behavior

- `DidarOrderSyncJob` is registered through `DataSyncExtension` and runs only when `DidarSync:Jobs:EnableOrderSyncJob=true`.
- The default interval comes from `DidarSync:Jobs:OrderSyncIntervalSeconds` and can be overridden under `DataSync:Jobs:DidarOrderSync`.
- Before order processing, an active completed product snapshot must exist when `DidarSync:OrderSync:RequireActiveProductSnapshot=true`.
- Each cycle reads retryable orders from `OrderSyncHistory`, then fetches new orders only up to the remaining `DidarSync:OrderSync:MaxOrdersPerRun` capacity, deduplicates by `DidarOrderId`, and processes the batch.
- Correction Phase 13 changed the cursor behavior: the Didar source limits page size to the remaining new-order capacity, and the orchestrator advances the cursor only after an order reaches `Success` or `Skipped`, so fetched-but-failed orders remain retryable instead of being skipped by the durable checkpoint.
- The orchestrator does not dispatch an already successful order again; it records `Skipped`.
- Mapping failures such as missing SKU or unresolved customer are recorded as `NotMapped`.
- Transient or unmapped exceptions are recorded as `Failed` and retried up to `DidarSync:OrderSync:RetryCount`.
- Manual endpoints `POST /v1/api/orders/sync/run` and `POST /v1/api/orders/sync/{didarOrderId}` use the same orchestrator.

## Phase 08 Outbox Behavior

- `DidarSyncOutboxHostedService` is an independent outbox loop controlled by `DidarSync:Outbox:Enabled`.
- The outbox is not the primary source of truth; items are seeded from the latest failed/retryable product and order histories.
- Product outbox type `ProductSyncByCode` uses the active projection for the same code and succeeds after successful or skipped sync.
- Order outbox type `OrderSyncByDidarOrderId` fetches the order from Didar by id and uses the same order orchestrator.
- When the continuous order job is enabled, order outbox does not run so order retry has a single engine.
- Product/order outbox work is deferred until the initial product sync marker exists.
- The initial marker is durable database state from the latest initial product batch only when it has final `Created`, `Updated`, or `Skipped` rows and no failed or in-flight rows.
- Failures release the lock and schedule the next attempt using exponential backoff with jitter.
- Operational outbox endpoints are `GET /v1/api/outbox` and `POST /v1/api/outbox/{id}/retry`.
- No guessed webhook/event inbound endpoint is added until the provider contract is confirmed.

## Phase 09 Runtime Hardening Behavior

- `DidarSyncStartupDependencyInitializer` initializes the database before the web pipeline opens.
- Transient database connection failures are retried with `DidarSync:Startup:RetryDelaySeconds`; unrecoverable failures stop startup.
- JWT is enabled through `JwtSecurityExtension`; the secret is read from `JWT_SECRET` or matching `Jwt` settings.
- Product, order, and outbox retry writes require `DidarSyncWrite`; outbox read accepts `DidarSyncRead` or `DidarSyncWrite`.
- The internal `CatalogService` `HttpClient` uses `ServiceAuthExtension.AddServiceAuth`; Didar uses provider-specific query-string auth with `DidarApi:ApiKeyQueryName=apikey`.
- EventBus and the ServiceAuth event bridge are registered in composition root, but event consumption remains disabled until the inbound provider contract is final.
- `DidarSyncRetentionCleanupHostedService` removes old product/order/webhook history and successful outbox rows according to `DidarSync:Cleanup`.
- Cleanup never removes successful order history because it is part of Didar-to-Sepidar idempotency.

## Didar API Alignment Behavior

- All Didar requests send the API key in query string as `apikey`; no assumed Bearer header is used for Didar.
- Product lookup uses `DidarApi:ProductSearchEndpoint` with `From`/`Limit`/`Criteria`; create/update uses the configurable save endpoint and official `Product` wrapper plus `ProductCategoryId`. Local source metadata is not sent as `Product.Fields` because live Didar product-save rejects unsupported metadata shapes with HTTP `400`.
- Didar invoice source uses `api/deal/search_v2` only as the deal carrier, then reads `AccountingInvoice/GetListByDealId` and `AccountingInvoice/Get` so only confirmed Didar invoice documents, not raw deals, can become Sepidar orders.
- The Didar parser reads official `Response`, `Response.List`, and `Response.TotalCount`; older fallbacks remain only for compatibility.
- If callers do not provide `changedAfter`, cursor value is read from `SyncCursor` using `DidarApi:OrderCursorName`.
- DidarSyncService registers `ServiceDiscoveryExtension`; Identity and OrderService calls prefer `ServiceDiscovery:Services` consumer config and keep `IDENTITY_BASE_URL`/`ORDER_BASE_URL` as compatibility fallbacks. Sepidar traffic is not configured directly in DidarSyncService.
- Correction Phase 13 cursor safety is implemented by limiting new-order fetches to the remaining processable capacity and advancing the cursor only after successful or skipped processing; retry-by-id reads remain cursor-neutral.
- Invoice statuses outside `DidarApi:ApprovedInvoiceStatuses` are filtered before core output; an empty approved-invoice filter returns no orders unless `DidarApi:AllowAllOrderStatuses=true`, which is rejected in production.
- Fetch by id uses `DidarApi:InvoiceGetEndpoint` and does not change the cursor.

## Correction Phase 13 Readiness

- Phase 13 remains open for final real Didar readiness mapping and final runtime migration sign-off. Cursor safety, product startup/schedule parity, production-safe status readiness validation, and customer lookup failure semantics are implemented.
- Problem 03 implementation work is corrected for CatalogService-backed product reads: Identity discovery consumer keys remain configured, `ServiceDiscoveryExtension` is registered, `IDENTITY_BASE_URL` and `ORDER_BASE_URL` are preserved, and service/env version is `0.1.23`. Direct Sepidar product/order traffic is forbidden in DidarSyncService. Real Consul read-back confirmed `CatalogSync:*` and `ProductSourceProvider=CatalogService`; real Vault read-back confirmed direct Sepidar/Didar-Sepidar portal keys are absent.
- Startup initial product sync and scheduled product snapshot jobs now build a Sepidar snapshot, sync active projections to Didar, and use a durable initial-sync marker that is not satisfied by a partial failed initial batch.
- Production order dispatch must not run with an empty approved-invoice status filter unless a service spec explicitly allows all statuses for a controlled non-production environment.
- Runtime migration is incomplete unless a successful Consul read under the active DidarSync prefix, Vault read with status `200`, merged `IConfiguration` verification, passing Consul discovery check, and one config/secret-dependent smoke endpoint are recorded.
- Customer lookup miss and customer lookup provider failure must be distinct: a confirmed empty/`404` lookup may create a customer when policy allows it, but `408`, `429`, `5xx`, timeout, network, auth/provider, malformed response, create failure, catalog/product resolve failure, or Sepidar order create failure must fail and remain retryable.

## Remaining Verification Work

- Phases 01 through 09 are implemented, but several persistence/dispatcher/job/outbox behaviors still need dedicated automated tests; Didar adapter tests pass 11 scenarios in `DidarSyncService.Infrastructure.Didar.Tests`.
- Phase 10 end-to-end is not complete and depends on real Didar and Sepidar smoke/live verification.
- Correction Phase 11 fixed the technical Didar API shape; live read-only Phase 12 confirmed product search can return array `Response` and deal search returns object `Response` with `TotalCount` and `List`. Order-sync rollout now additionally requires an approved-invoice sample from the invoice endpoint.
- Correction Phase 12 ran product/deal read-only smoke and controlled product write smoke with a real API key; `deal-get` still needs `DIDAR_SMOKE_DEAL_ID`.
- A deal sample with line/customer/address data, real status/marker, and Sepidar verification is still required before Phase 10 can be Done.

## Runtime Rules

- Startup treats database connectivity as a hard dependency and retries until ready.
- Broker/event bus connectivity is retried and transient failure must not terminate the process.
- The order job does not run until an active completed product snapshot exists unless `DidarSync:OrderSync:RequireActiveProductSnapshot=false`.
- Order dispatch uses `DidarSync:OrderDispatch` defaults plus `ORDER_BASE_URL` fallback for authenticated `OrderService` dispatch.
- DidarSync service authentication requests `catalog.read order.write`; the Identity `didarsync-service` client must include both scopes so CatalogService reads and OrderService writes are authorized.
- CatalogService/Didar connection, timeout, and throttling failures are retryable.
- Data validation failures are stored as `Skipped` or `NotMapped` and are not retried forever without source data changes.
- Operational endpoints must be protected by JWT and service-specific read/write policies.
- Retention cleanup must not delete successful order rows because unique success history is part of idempotency.

## Configuration Groups

- `DidarSync`: service-level settings, jobs, startup, outbox, and provider selection.
- `DidarSyncDb`: database provider, connection, and timeout.
- `CatalogSync`: CatalogService-backed product source settings.
- `DidarApi`: Didar base URL, auth, timeout, paging, rate limit, and mapping.
- `ServiceAuth`: internal service-to-service communication.
- `EventBus`: event consumption and internal event publication when needed.
- Centralized runtime provider bootstrap uses `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, and `SECRET_STORE_PATH`; dependency `*_BASE_URL` keys remain compatibility fallbacks unless the service spec explicitly removes them.
- Operational histories use 24-hour default retention and bounded daily purge transactions; only the latest successful history per order remains protected for idempotency.
- The dedicated DidarSync SQL Server database uses `SIMPLE` recovery; customer/Sepidar databases are never modified.

## Last Updated

- 2026-06-02
