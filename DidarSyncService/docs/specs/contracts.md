[فارسی](./contracts.fa.md) | [English](./contracts.md)

# DidarSyncService Contracts Spec

## Current Contract Status - 2026-05-31

- Internal core, persistence, orchestrator, outbox, and runtime contracts are implemented for phases 01 through 09.
- The Didar API contract has been corrected for query-string auth, response envelope, and paging.
- Exact Didar field mapping is not fully final and must be stabilized in this file after sandbox samples with data.
- Phase 10 end-to-end has not produced a rollout-ready contract yet.
- Correction Phase 13 is open; the cursor, product job, readiness-filter, runtime migration, and customer lookup failure contracts below are target corrections and must not be treated as fully implemented until tests and runtime evidence exist.

## Provider/Core Contract

- Application and Domain must not see CatalogService/Sepidar-provider or Didar-specific DTOs.
- CatalogService-backed product source maps products into `DidarProductSyncInput`.
- Didar order source maps orders/deals into `DidarOrderSyncInput`.
- Didar dispatcher/gateway is responsible only for create/update product in Didar.
- Direct Sepidar dispatcher behavior is removed from DidarSyncService; order dispatch must use an internal service contract before it can be enabled.
- Providers are selected by configuration, but the current product source is CatalogService-backed and the CRM destination/order source is Didar.
- `DidarSyncService` is a full replacement for the official Didar-Sepidar integration for the configured data scope, not a supplement.
- No other service/integration may create Sepidar orders/invoices for the same Didar orders; otherwise this service cannot prevent external duplicates.
- Didar API is the approved-invoice source and product destination; Sepidar API is not called directly by DidarSyncService.
- If the official Didar-Sepidar integration is enabled for the tenant, overlapping write paths must be disabled or separated by marker/data domain before enabling this service.

## Phase 03 CatalogService Product Source Contract

- `ISepidarProductSource` is the core product-source contract; its implementation must read products from CatalogService, not Sepidar API.
- `FetchAllProductsForSnapshotAsync(pageSize, cancellationToken)` fetches all product pages sorted by code.
- `FetchProductBatchAsync(pageNumber, pageSize, cancellationToken)` returns one page and `TotalCount`.
- `FetchProductByCodeAsync(code, cancellationToken)` supports single-product sync and future outbox/event flows; it returns `null` when no product exists.
- CatalogService response DTOs are allowed only in `DidarSyncService.Infrastructure.Sepidar`.
- Product list parsing must accept both object envelopes with `items`/`Items` and direct array responses returned by CatalogService-compatible routes.
- Direct array product responses are treated as complete single-page snapshots; the source must not keep requesting additional pages when the downstream API ignores paging parameters.
- Provider mapper fills `ProviderProductId`, `Code`, `Title`, `Description`, `IsActive`, `StockQuantity`, `RegularPrice`, `UnitTitle`, `CategoryTitle`, `ImageUrl`, `Weight`, `RawPayload`, and `RawVersionHash`.
- `RegularPrice` resolves from `regularPrice`, then `consumerFee`, then the first usable `prices[].value`.
- `StockQuantity` resolves from `stockQuantity`, then `stock`.
- Full snapshot must propagate HTTP/fetch failures and must not silently create an empty snapshot.

## Phase 04 Didar Product Gateway Contract

- `IDidarProductGateway` is the only core contract for sending products to Didar.
- `FindProductByCodeAsync(code, cancellationToken)` looks up only by exact `Code`/`SKU`/`ProductCode` and returns `null` when no exact match is found.
- `CreateProductAsync(input, cancellationToken)` creates a Didar product from `DidarProductSyncInput` and returns Didar product id, request payload, and response payload.
- `UpdateProductAsync(didarProductId, input, cancellationToken)` updates only the product resolved by lookup for the same code.
- Didar auth for every request uses query string with default name `apikey`; no assumed `Authorization` header is sent to Didar.
- Product lookup uses official product search with payload `From`, `Limit`, and `Criteria`; criteria includes exact `Code`, `SKU`, `ProductCode`, and `Keywords` values for the source product code.
- Didar responses are read from official `Response`; lookup supports array `Response`, `Response.List`, `Response.Product`, and previous compatibility fallbacks.
- Unrelated Didar search results must not be treated as an update target; the orchestrator creates the source product when no exact product-code match is returned.
- Product create uses the configurable save endpoint; update uses the configurable update endpoint and must include the resolved product id in the route. If legacy config omits `{id}`, the gateway appends the id segment.
- Official product payload is wrapped inside `Product` and includes only the Didar write fields proven by smoke: `Title`, `Code`, `Unit`, integer JSON `UnitPrice`, `Description`, `IsActive`, and `ProductCategoryId`; when the source description is empty, `Description` falls back to the product title. Update also sends the resolved product id in `Product.Id`.
- Internal source metadata such as SKU, stock, category title, image, weight, provider id, and raw hash stays in local projection/history and is not sent as `Product.Fields`, because live Didar product-save rejects unsupported metadata shapes with HTTP `400`.
- Failed Didar product writes preserve the outbound request payload and Didar response payload in product sync history when the gateway receives a non-success response.
- Didar gateway settings include `DidarApi:ApiKeyQueryName`, product search/save/update/categories endpoints, `DefaultProductCategoryId`, search field names, and retry/rate-limit settings.
- Retry applies only to `429` and `5xx`; rate limit follows `DidarApi:RateLimitPerMinute`.

## Phase 04 Product Sync Orchestrator Contract

- `IDidarProductSyncOrchestrator.SyncActiveSnapshotAsync` reads active snapshot projections page by page.
- `SyncSingleByCodeAsync` uses only the active projection for the same code and returns `null` when no active projection exists.
- `SyncSingleAsync` looks up the product in Didar before create/update.
- Missing lookup result triggers create; found lookup result triggers update for the same `DidarProductId`.
- Products without code, inactive products, products without positive stock, or products without positive price are recorded as `Skipped` according to `DidarSync:ProductSync:*`.
- If the latest successful/skipped history already matches the same snapshot and values, new sync is recorded as `Skipped` to avoid duplicate work.
- Gateway or persistence failures are recorded as `Failed` in `ProductSyncHistory`, and batch execution continues.
- Product sync type is only `Normal`; no attribute/variation contract exists.

## Phase 05 Didar Order Source Contract

- `IDidarOrderSource` is the only core contract for reading approved invoice documents from Didar for order sync.
- `FetchOrdersAsync(changedAfter, statuses, maxItems, cancellationToken)` fetches changed invoices after the input cursor/time page by page and limits the Didar page size to `maxItems` when a remaining processable capacity is supplied.
- If `changedAfter` is `null`, source reads cursor `DidarApi:OrderCursorName` from `SyncCursor`.
- Correction Phase 13 cursor safety is implemented by requesting only the remaining processable new-order capacity and advancing the durable cursor only after fetched orders finish with `Success` or `Skipped`. Fetching retry/manual orders by id does not advance the durable cursor.
- `AdvanceProcessedCursorAsync(processedOrders, cancellationToken)` advances `DidarApi:OrderCursorName` to the latest processed order timestamp after orchestration confirms a final successful/skipped outcome.
- `FetchOrdersByIdsAsync(ids, cancellationToken)` reads specific invoice ids for retry/manual paths without advancing cursor.
- Didar order response DTOs are allowed only in `DidarSyncService.Infrastructure.Didar`.
- Didar source uses configurable invoice endpoints, not deal status or an assumed `orders` endpoint; runtime discovery starts from `api/deal/search_v2` and then reads confirmed invoice headers through `AccountingInvoice/GetListByDealId`.
- Paging stops by `Response.TotalCount` and `From + fetchedCount`; partial page is only a fallback stop condition.
- Invoice list is read from `Response.List` for direct invoice endpoints or `Response.Invoices` for Didar accounting invoice headers; parser is not limited to `data/items/orders`.
- Didar accounting invoice detail is read through `DidarApi:InvoiceGetEndpoint` and parsed from `InvoiceResponse`, including `Items`, `ProductCode`, `InvoiceType`, and `FinalPrice`.
- Mapper fills `DidarOrderId` with the Didar invoice id, optional `DidarDealId`, `DidarInvoiceId`, `OrderNumber`, approved invoice `Status`, `CreatedAt`, `UpdatedAt`, customer, billing address, `Currency`, `TotalAmount`, `DiscountAmount`, `TaxAmount`, lines, and `RawPayload`.
- Status filtering applies before core output using method argument statuses or `DidarApi:ApprovedInvoiceStatuses`.
- If no approved invoice statuses are configured and `DidarApi:AllowAllOrderStatuses=false`, Didar invoice fetch returns no orders and does not advance the cursor.
- `DidarApi:AllowAllOrderStatuses=true` is allowed only for controlled non-production tests; production options validation rejects it.
- Didar order source settings include invoice search/get endpoints, cursor name, search field names, approved invoice statuses, and explicit non-production allow-all mode. `DidarApi:AllowedOrderStatuses` is obsolete and must not be used as production readiness.
- Auth, retry, and rate-limit follow the same Didar gateway policy.

## Phase 06 Order Dispatcher Contract

- `ISepidarOrderDispatcher` remains the core order-dispatch contract for history/orchestrator compatibility, but the registered implementation must not call Sepidar directly.
- `CreateOrderAsync(input, cancellationToken)` dispatches to the internal `OrderService` create-order endpoint over authenticated service HTTP; `OrderService` owns the Sepidar write.
- Direct Sepidar customer lookup/create, quotation create, session/header handling, and direct endpoint configuration are not allowed in DidarSyncService.
- Didar order dispatch uses a deterministic `BasketId` derived from the Didar invoice id so `OrderService` idempotency prevents duplicate Sepidar quotations/orders on retry.
- Each order line must still have valid SKU, positive quantity, and resolvable unit price when a future internal dispatch contract is added.
- SKU resolution for validation must use `ISepidarProductSource.FetchProductByCodeAsync`, which reads from CatalogService.
- Successful dispatcher payload fields remain part of order history for compatibility, but no success is produced without an internal dispatch contract.
- Dispatcher does not write order history; orchestrator and persistence enforce final status and duplicate prevention.

## Phase 07 Order Sync Orchestrator Contract

- `IDidarOrderSyncOrchestrator` is the only core/API/job contract for order orchestration.
- `SyncPendingOrdersAsync` creates a new batch, reads retry candidates from `OrderSyncHistory`, fetches new orders from `IDidarOrderSource.FetchOrdersAsync(null, null, remainingCapacity)` only when retry orders leave capacity, and deduplicates by `DidarOrderId`.
- Correction Phase 13 cursor contract: `IDidarOrderSource.FetchOrdersAsync` must limit Didar page `Limit` to the requested remaining capacity and must not advance the cursor during fetch. `SyncBatchAsync` advances the cursor only for `Success` or `Skipped` results. Retry candidates fetched by id must never advance the cursor.
- `SyncBatchAsync` processes every order with the same `BatchId` and returns `Success`, `Failed`, `Skipped`, `NotMapped`, and `Processed` counters.
- `SyncOrderAsync` checks latest history and previous success before dispatch; successful or skipped orders are not dispatched again.
- `SyncOrderByDidarOrderIdAsync` reads specific orders with `FetchOrdersByIdsAsync` and runs manual/retry flow without cursor changes.
- When `DidarSync:OrderSync:RequireActiveProductSnapshot=true`, orchestration requires completed initial product sync history for the latest initial batch; the latest initial batch must have at least one final successful/skipped row and no failed, pending, or processing rows.
- Retry applies only to latest histories with status `Pending`, `Processing`, `Failed`, or `NotMapped`, up to `DidarSync:OrderSync:RetryCount`.
- `SepidarOrderDispatchMappingException` is recorded as `NotMapped`; other exceptions are recorded as `Failed` and do not stop the batch.
- Successful dispatcher payloads are stored in order history.
- Request payload and stack trace storage are controlled by `DidarSync:OrderSync:StoreRequestPayload` and `StoreStackTraces`.
- `DidarOrderSyncJob` is registered in `DataSyncExtension` as `DidarOrderSync`.
- `DidarInitialProductSyncJob` is registered in `DataSyncExtension` as `DidarInitialProductSync`, runs on startup through DataSync, and is internally gated by `DidarSync:Jobs:EnableInitialProductSyncOnStartup`.
- Initial product sync is idempotent: if `IProductSyncHistoryRepository.HasCompletedInitialSyncAsync` returns true, startup initial sync does not build a new snapshot or dispatch products.
- `HasCompletedInitialSyncAsync` is true only for the latest initial product batch when it contains at least one final `Created`, `Updated`, or `Skipped` row and contains no `Pending`, `Processing`, or `Failed` rows.
- `IProductSnapshotSyncRunner.RunOnceAsync(source)` builds a CatalogService-backed snapshot and runs product sync over the active snapshot with `isInitialSync=true`.
- `DidarProductSnapshotDailyHostedService` schedules `IProductSnapshotSyncRunner.RunOnceAsync("DailyProductSnapshotSchedule")` at `DidarSync:Jobs:ProductSnapshotRunAtLocalTime` in `DidarSync:Jobs:ProductSnapshotScheduleTimeZoneId` when `EnableProductSnapshotSchedule=true`.
- Job runs only when `DidarSync:Jobs:EnableOrderSyncJob=true` and `CatalogSync:Enabled=true`.
- `DidarInitialProductSyncJob` throws when the startup product batch has failed product rows, so order sync/outbox gates are not opened by a partial initial product sync.
- Startup initial product sync and scheduled product snapshot settings are contractual only when backed by jobs that build a snapshot, sync active projections, and store a durable initial-sync marker.
- Manual order endpoints are `POST /v1/api/orders/sync/run` and `POST /v1/api/orders/sync/{didarOrderId}`.

## Phase 08 Outbox Contract

- `ISyncOutboxRepository` is the only outbox persistence contract for core/API/processor.
- Outbox types are only `ProductSyncByCode` and `OrderSyncByDidarOrderId`.
- Key is product code/SKU for products and `DidarOrderId` for orders.
- Outbox unique key is `(Type, Key)`; new failed history for the same key can reopen a previous successful item through `Source`.
- `GetDueAsync` returns only `Pending` or `Failed` items with due `NextAttemptAt` and expired lock.
- `TryAcquireAsync` must be atomic and move the item to `Processing`.
- `MarkSucceededAsync`, `MarkFailedAsync`, and `RetryAsync` update lock, attempt, completion, and next-attempt state according to their names.
- `DidarSyncOutboxHostedService` is controlled by `DidarSync:Outbox` interval, batch size, lock duration, and backoff settings.
- Product processor seeds latest failed `ProductSyncHistory` rows up to `DidarSync:ProductSync:RetryCount`.
- Order processor seeds latest retryable `OrderSyncHistory` rows up to `DidarSync:OrderSync:RetryCount`, but does not seed/process orders when the continuous order job is enabled.
- Product outbox is not deferred by the initial product sync marker; it must replay latest failed `ProductSyncHistory` rows so failed Didar upserts are retried even while the initial batch remains incomplete.
- Order outbox is deferred until `IProductSyncHistoryRepository.HasCompletedInitialSyncAsync` returns true, because order mapping still depends on product readiness.
- `HasCompletedInitialSyncAsync` returns true when an initial product history row has `Created`, `Updated`, or `Skipped` status.
- Product outbox first calls `IDidarProductSyncOrchestrator.SyncSingleByCodeAsync(code, "Outbox")`; when no active projection exists, it reconstructs the product from the latest failed history/request payload and calls `SyncSingleAsync` so the product is still upserted in Didar.
- Order outbox calls `IDidarOrderSyncOrchestrator.SyncOrderByDidarOrderIdAsync(didarOrderId, "Outbox")`.
- Failure backoff is exponential: `BaseDelaySeconds * 2^(attempt-1)` capped by `MaxDelayMinutes` with small jitter.
- Outbox endpoints are `GET /v1/api/outbox?status={status}&limit={limit}` and `POST /v1/api/outbox/{id}/retry`.
- No webhook/event inbound controller is added in Phase 08 without a confirmed provider contract.

## Phase 09 Runtime Hardening Contract

- `DidarSyncStartupDependencyInitializer` runs during web startup before `UseSwaggerExtension`/`MapControllers`.
- `DidarSyncDbInitializer` applies pending migrations through `MigrateAsync` and uses `EnsureCreatedAsync` when no migration exists.
- `DbException`, `SqlException`, `NpgsqlException`, and `TimeoutException` are retryable database connection failures.
- Startup retry delay is read from `DidarSync:Startup:RetryDelaySeconds` with a minimum of one second.
- JWT is registered through `JwtSecurityExtension` using `Jwt` settings and `JWT_SECRET`.
- `DidarSyncWrite` accepts role `SuperAdmin` or scope `didarsync.write`.
- `DidarSyncRead` accepts role `SuperAdmin` or scopes `didarsync.read` and `didarsync.write`.
- Product/order write and outbox retry endpoints require `DidarSyncWrite`; outbox list requires `DidarSyncRead`.
- `ServiceAuthExtension` is registered in API; named `CatalogService` client uses `AddServiceAuth`.
- Didar auth is provider-specific and uses `DidarApi:ApiKey` as query string with `DidarApi:ApiKeyQueryName`.
- `MessagingExtension`, `EventBusExtension`, and `AddServiceEventAuth` are registered; event consumption activates only with `EventBus:ConsumerEnabled=true`.
- `DidarSyncRetentionCleanupHostedService` is controlled by `DidarSync:Cleanup:*`.
- Cleanup removes old completed product history, completed non-success order history, old webhook history, and old successful outbox rows.
- Cleanup deletes superseded successful order histories but always retains the latest successful row for each Didar order as the valid idempotency record.
- Cleanup defaults to 24-hour retention and deletes at most `BatchSize` rows per transaction, pausing `BatchDelayMilliseconds` between batches.
- Cleanup deletes inactive product snapshots older than `ProductSnapshotRetentionDays`; their projections are removed first in bounded batches, while the active snapshot is never deleted.
- SQL Server startup sets only the dedicated DidarSync database to `SIMPLE` recovery so transaction-log space can be reused.

## Domain Models

- `DidarProductSyncInput`: provider id, code, title, description, active flag, stock, regular price, unit/category/image/weight, snapshot id, raw version hash.
- `DidarOrderSyncInput`: Didar order id, order number, status, timestamps, customer, billing address, currency, totals, items, and raw payload.
- `DidarOrderCustomerInput`: Didar customer id, full name, mobile, phone, and email.
- `DidarOrderAddressInput`: province, city, address line, and postal code.
- `DidarOrderLineInput`: Didar product id, SKU, title, quantity, unit price, discount, and tax.

## Ports

- `ISepidarProductSource`: fetch all products, a product batch, or one product by code.
- `IDidarProductGateway`: find/create/update product by Didar contract.
- `IDidarOrderSource`: fetch changed orders or specific orders by id.
- `ISepidarOrderDispatcher`: create Sepidar order/quotation.
- `IProductSnapshotBuilder`: build Sepidar product snapshot.
- `IDidarProductSyncOrchestrator`: sync active snapshot, batch, single product, or active product by code.
- `IDidarOrderSyncOrchestrator`: sync pending orders, a batch, one order, or one Didar order id.
- `ISyncOutboxRepository`: enqueue, page, due-fetch, acquire, succeed, fail, and retry outbox items.

## Project And DI Contract

- Service projects: `DidarSyncService.Api`, `Application`, `Domain`, `Infrastructure`, `Infrastructure.Sepidar`, and `Infrastructure.Didar`.
- `Api` is composition root and references Application, Infrastructure, Logging, and Swagger.
- `Application` holds options and core contracts and does not depend on Didar/Sepidar DTOs.
- `Domain` remains framework- and provider-independent.
- `Infrastructure` registers general service DI and introduces providers to composition root.
- `Infrastructure.Sepidar` registers only Sepidar options and clients.
- `Infrastructure.Didar` registers only Didar options and clients.
- The scaffold phase policy name `DidarSync` becomes strict JWT-backed runtime policies in Phase 09.

## Product Contract

- SKU/code is the only product idempotency key between Sepidar and Didar.
- Product create is allowed only when Didar lookup finds no product with the same code.
- Product update is allowed only for the product resolved by the same code.
- Duplicate source Sepidar code is a snapshot validation error unless a later mapping policy explicitly accepts latest-wins.
- Product sync history stores provider product id/code, Didar product id, snapshot id, status, regular price, and stock.
- There is no contract for attribute, variation, parent SKU, or term sync.

## Product Snapshot Contract

- `POST /v1/api/products/sync/snapshot` calls `IProductSnapshotBuilder.BuildSnapshotAsync`.
- `POST /v1/api/products/sync/run` calls `IDidarProductSyncOrchestrator.SyncActiveSnapshotAsync`.
- `POST /v1/api/products/sync/{code}` uses the active projection for that code and returns `404` when none exists.
- `POST /v1/api/orders/sync/run` processes new and retryable orders.
- `POST /v1/api/orders/sync/{didarOrderId}` processes one order without cursor change and returns `404` when no order exists or product snapshot gate is not ready.
- Successful snapshot run creates `Building`, stores projections, marks new snapshot `Completed`/active, archives old active snapshot, and soft-deletes old projections.
- Duplicate source code is validated before projection save and fails the current snapshot.
- Fetch, parse, or persistence errors fail the current snapshot, store `ProductSnapshot.ErrorMessage`, and rethrow.
- Snapshot response includes id, provider, version, status, active flag, totals, timestamps, and error.
- Product sync run response includes batch id and created/updated/failed/skipped/processed counters.

## Order Contract

- Order idempotency is based on `DidarOrderId` and `OrderNumber` when available.
- Orders are processed only for configured statuses.
- Orders with missing SKU or SKU not found in Sepidar are stored as `NotMapped`.
- Orders with incomplete customer data must resolve/create customer according to policy or become `NotMapped`.
- Successful Sepidar dispatch returns Sepidar order/invoice id and resolved customer id.
- Order sync history stores request payload, response payload, error, and attempt according to retention/settings.

## Persistence Contract

- Persistence schema is `didar`.
- Main tables: `ProductSnapshot`, `ProductProjection`, `ProductSyncHistory`, `OrderSyncHistory`, `WebhookHistory`, `SyncOutbox`, and `SyncCursor`.
- Active snapshot is unique per provider.
- Active projection is unique by `(SnapshotId, ProviderProductCode)`.
- Successful order history prevents duplicate Sepidar order creation.
- `ProductSnapshot` has unique `(Provider, Version)` and filtered active unique `(Provider, IsActive)`.
- `ProductProjection` belongs to snapshot, cascades on snapshot delete, and stores source fields plus raw payload/hash.
- `ProductSyncHistory` stores status `Pending`, `Processing`, `Created`, `Updated`, `Failed`, or `Skipped`.
- `OrderSyncHistory` stores status `Pending`, `Processing`, `Success`, `Failed`, `Skipped`, or `NotMapped`, with filtered unique `DidarOrderId` for `Success`.
- `SyncOutbox` has unique `(Type, Key)` and statuses `Pending`, `Processing`, `Failed`, `Succeeded`.
- `SyncCursor` has unique `Name` and may store string, datetime, or long cursor value.

## API Contract

- `GET /v1/api/health`
- `POST /v1/api/products/sync/snapshot`
- `POST /v1/api/products/sync/run`
- `POST /v1/api/products/sync/{code}`
- `GET /v1/api/products/history`
- `POST /v1/api/orders/sync/run`
- `POST /v1/api/orders/sync/{didarOrderId}`
- `GET /v1/api/orders/history`
- `GET /v1/api/outbox`
- `POST /v1/api/outbox/{id}/retry`
- All operational endpoints require JWT and dedicated read/write policy.
- Health endpoint is unauthenticated and returns basic `status`, `service`, and `timestamp`.

## Runtime Configuration Contract

- `DidarSync:*`: provider selection, startup, jobs, product sync, order sync, order dispatch, outbox, and cleanup.
- `Jwt:*`: JWT issuer/audience/secret settings, with secret from env where needed.
- `Messaging:*`, `EventBus:*`: broker and event behavior.
- `CatalogSync:*`: CatalogService-backed product source endpoint, timeout, and default stock id.
- `DidarApi:*`: Didar base URL, API key, query field names, endpoints, paging, retry, and rate limits.
- `DidarSyncDb:*`: database provider, connection, and timeout.
- `ServiceAuth:*`: internal M2M communication.
- `ServiceDiscovery:Services:Identity`: discovery-first consumer target for Identity; legacy `IDENTITY_BASE_URL` stays as compatibility fallback.
- `CATALOG_BASE_URL`: compatibility fallback for CatalogService product reads.
- `ORDER_BASE_URL`: compatibility fallback for authenticated OrderService order dispatch.
- Centralized non-sensitive runtime settings must be provisioned in Consul using slash-separated kebab-case under the DidarSync service prefix and loaded into PascalCase `IConfiguration` keys.
- Secrets must be provisioned in Vault with UPPER_CASE single-underscore keys, including `DIDAR_API_KEY`, database password, JWT secret, service auth client secret, provider tokens, and any credential-like value.
- Environment/bootstrap-only keys are `ASPNETCORE_ENVIRONMENT`, `ASPNETCORE_URLS`, `DIDARSYNC_APP_VERSION`, `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, and `SECRET_STORE_PATH`.
- This spec explicitly removes the DidarSync `SEPIDAR_BASE_URL` fallback because DidarSyncService must not call Sepidar directly. `CATALOG_BASE_URL` replaces it for CatalogService-backed product reads.
- Problem 03 partial evidence on 2026-06-01: Consul app-config read returned HTTP `200`, Vault secret read returned HTTP `200`, and Identity/Sepidar discovery consumer keys were provisioned under Consul.
- Migration completion still requires merged `IConfiguration` verification through the running service, passing Consul discovery check for DidarSyncService, and one config/secret-dependent smoke endpoint.

## Config Defaults

- Product source provider: `CatalogService`; product destination provider: `Didar`.
- Order source provider: `Didar`; order destination provider: `Sepidar`.
- Startup retry delay: `10`.
- Product startup/schedule jobs disabled by default.
- Order sync job disabled by default.
- `DidarSyncDb:Provider`: `Postgres`.
- Swagger title: `DidarSyncService API`.
- `EventBus:Enabled`: `false`.
- `DidarApi:ApiKeyQueryName`: `apikey`.
- Product endpoints: `api/product/search`, `api/product/save`, `api/product/save`, `api/product/categories`.
- Default product category id: environment-specific; after runtime migration it belongs in Consul app-config when non-sensitive, not as a hard local default.
- Search fields: `From`, `Limit`, `Criteria`.
- Invoice endpoints: `api/deal/search_v2`, `api/AccountingInvoice/GetListByDealId`, `api/AccountingInvoice/Get`, `api/AccountingInvoice/GetSellerInfo`.
- Order cursor name: `DidarApprovedInvoices.ChangedAfter`.
- `DidarApi:ApprovedInvoiceStatuses`: empty means invoice fetch is disabled unless `DidarApi:AllowAllOrderStatuses=true`; production Didar accounting invoices currently use `Invoice` for approved/non-canceled invoice documents.
- `DidarApi:AllowedOrderStatuses`: obsolete; deal/order status does not satisfy production readiness.
- `DidarApi:AllowAllOrderStatuses`: `false`; may be enabled only for controlled non-production tests. Production startup fails fast when this is enabled or when no approved invoice status exists.

## External API Discovery Contract

- The 2026-05-30 read-only smoke confirmed:
- `api/product/search` responds HTTP 200 with `From`/`Limit`/`Criteria` and query-string `apikey`.
- `api/product/categories` responds HTTP 200 and returns the current production category with `Id` and `Title`.
- `api/product/save` with wrapper `Product` and valid `ProductCategoryId` created a test product with HTTP 200.
- Product search after write returned array `Response` containing the created product, `Category`, `ProductCategoryId`, `ProductPrices`, and `Variants`; parser must accept array `Response` as product list.
- `api/deal/search` responds HTTP 200 with `From`/`Limit`/`Criteria` and query-string `apikey`.
- Current deal search sample returned object `Response` with `TotalCount` and empty `List`; deal search is retained only as historical discovery context, not as order-sync readiness.
- Final invoice endpoint shape, approved status values, line item path, customer path, and address path must be verified in the integration phase with Didar sandbox samples.
- Before Phase 10 is Done, this file must record final invoice criteria, approved status marker, invoice fields, line item path, customer path, and address path.
- Didar adapter remains mockable behind `IDidarProductGateway` and `IDidarOrderSource`.
- No Didar endpoint may be hard-coded in Application or Domain.

## Didar Sandbox Smoke Contract

- Smoke tool lives in `DidarSyncService.Tools.DidarSmoke` and does not depend on database or runtime service.
- Required env: `DIDAR_API_BASE_URL`, `DIDAR_API_KEY`.
- Optional env covers query name, product/deal endpoints, search fields, product code, deal id, write enablement, write product code/id, and samples directory.
- Smoke outputs must be sanitized and stored under `docs/specs/integration-samples/`.
- Missing base URL or API key must stop the runner with non-zero exit and write only sanitized preflight summary.
- HTTP/network failures must not crash the whole runner; each smoke records failed result plus sanitized response/error.
- Query string, API key, token, password, secret, and `apikey` values must be redacted from endpoints, responses, raw bodies, and error messages.

## Last Updated

- 2026-06-02
