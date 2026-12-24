[فارسی](./acceptance.fa.md)

# CatalogService Acceptance Spec

## Positive Scenarios

1. `GET /v1/api/Product/ByCode/{code}` returns `200` and product payload when code exists.
2. `GET /v1/api/Product/ByCode/{code}` response payload exactly matches `GET /v1/api/Product/{id}` for the same product.
3. `GET /v1/api/Product/WithoutImageExcel` (without `trackId`) returns `pending` and a non-empty `trackId` when no active job exists.
4. Calling `GET /v1/api/Product/WithoutImageExcel` again during active job returns same `trackId` with `pending`.
5. `GET /v1/api/Product/WithoutImageExcel?trackId={id}` returns `success` + non-empty `downloadUrl` after background generation finishes.
6. `GET /v1/api/Product/WithoutImageExcel/Download/{id}` returns `.xls` with four expected columns.
7. Image count in report is derived from MinIO object listing for all unresolved candidates (not skipped due candidate cap).
8. When `CT:Enabled=true`, Item insert Change Tracking change publishes `CatalogProductCreatedIntegrationEvent` on EventBus.
9. When `CT:Enabled=true`, Item current-row update publishes `CatalogProductUpdatedIntegrationEvent` on EventBus.
10. When `INV.ItemStockSummary.Quantity` transitions from `<=0` to `>0` (insert/update per warehouse), Catalog publishes `CatalogProductBecameAvailableIntegrationEvent` on EventBus.
11. Published CT integration events include `ImageUrl` when product image can be resolved from MinIO.
12. CT integration event publishing is available only in `SepidarDB` provider mode; `SepidarRest` does not register the CT hosted service or SQL Server provider.
13. In `SepidarDB` mode, `GET /v1/api/Product` and `GET /v1/api/Product/ByCode/{code}` return stock from the requested warehouse when `stockId` is provided; otherwise they return the sum of all warehouse quantities from `INV.ItemStockSummary`.
14. With `SepidarDb:StockSourceField` configured, a numeric field value on the configured stock-source table (including zero) is authoritative for that item; when the item row or a numeric value is absent, the item is marked as lacking a stock-source value so WooCommerce synchronization leaves its existing stock and price unchanged.
15. With `SepidarDb:StockSourceField` unset, existing SepidarDB inventory calculation and downstream synchronization behavior remain unchanged.
16. `GET /v1/api/Product` returns products regardless of `IsActive`, `IsSellable`, or `ItemType` unless filtered explicitly by request parameters.
17. Products without any price rows are still returned with empty `Prices` and `MinPrice`/`MaxPrice` set to `null`.
18. With `ServiceProvider:DefaultProvider=SepidarDB` and `CT:AutoEnable=true` on SQL Server Express, Catalog remains healthy after startup, Change Tracking is enabled for its mapped tables, and no SQL Server Agent/CDC capture job is required.

9. When `INV.ItemStockSummary.Quantity` transitions from `<=0` to `>0` (insert/update per warehouse), Catalog publishes `CatalogProductBecameAvailableIntegrationEvent` on EventBus.
10. Published CT integration events include `ImageUrl` when product image can be resolved from MinIO.
11. CT integration event publishing is available only in `SepidarDB` provider mode; `SepidarRest` does not register the CT hosted service or SQL Server provider.
12. With `ProductVisibility:MinimumStock=5`, paged product reads still return active/sellable products below stock `5`; clients classify them as unavailable while keeping them visible.
13. By-id and by-code reads return the product below the configured stock threshold so its unavailable detail page remains reachable.
14. Checkout validation rejects a product whose live stock is below `ProductVisibility:MinimumStock`, even when the requested quantity is less than the remaining stock.
15. A paged product read resolves supported MinIO media on a cold media-cache miss and returns it in `Media`, matching the media returned by the corresponding by-id read.

## Negative Scenarios

1. `GET /v1/api/Product/ByCode/{code}` returns `404` for unknown code.
2. `GET /v1/api/Product/ByCode/{code}` returns validation error for empty/invalid code.
3. `GET /v1/api/Product/WithoutImageExcel?trackId=<unknown>` returns failed status with human-readable message.
4. `GET /v1/api/Product/WithoutImageExcel/Download/{id}` returns `409` if pending and `422` if generation failed.

## Operational Scenario

1. Service builds successfully after adding new handlers and controller actions.
2. Service starts with RabbitMQ/EventBus configuration and publishes integration events successfully.
3. When `ServiceProvider:DefaultProvider=SepidarDB` and SQL Server is temporarily unavailable during startup, service waits and retries with configurable delay (default 5s) until DB is reachable before completing startup.
4. During runtime, transient DB connectivity failures (connection timeouts, network errors, SQL Server exceptions) trigger automatic retries; operations resume after DB recovers without service restart or request failure.
5. Retry attempts are logged selectively (first attempt + every Nth attempt per `SepidarDb:Retry:LogEveryAttempts`, default 5) to prevent log spam while maintaining observability.
6. All repository operations (Item, Unit, Currency, SaleType, Stock, Price) block indefinitely on connectivity loss until DB becomes available, ensuring no partial or failed results during transient outages.

## Last Updated

- 2026-05-14

3. The full non-paged item feed is warmed no more frequently than every five minutes; an unavailable provider may use a read-model snapshot for at most fifteen minutes, and it must not authorize a checkout.

## Last Updated

- 2026-09-01
