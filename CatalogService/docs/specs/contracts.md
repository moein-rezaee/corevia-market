[فارسی](./contracts.fa.md)

# CatalogService Contracts Spec

## API Base

- `http://<host>:5267/v1/api`

## New Contracts

### 1) Get Product By Code

- Method: `GET`
- Route: `/v1/api/Product/ByCode/{code}`
- Input:
  - Route `code` (string, required)
- Output:
  - `200 OK` with `ProductDto`
  - Payload contract and mapping are exactly the same as `GET /v1/api/Product/{id}` for the resolved product.
  - `404 Not Found` if no product matches
  - `400` on validation failure

### 2) Export Products Without Image

- Method: `GET`
- Route: `/v1/api/Product/WithoutImageExcel`
- Input:
  - Optional query: `trackId` (string)
- Output:
  - `200 OK` with status payload:
    - `trackId`
    - `status`: `pending` | `success` | `failed`
    - `message`
    - `downloadUrl` (present only when `status=success`)
    - `requestedAtUtc`, `completedAtUtc`
  - Behavior:
    - Without `trackId`: if an active job exists, returns its `pending` status; otherwise starts a new background job and returns `pending`.
    - With `trackId`: returns current status for that track ID.
    - Unknown/expired track ID returns a failed status with a human-readable message.

### 3) Download Products Without Image Excel

- Method: `GET`
- Route: `/v1/api/Product/WithoutImageExcel/Download/{trackId}`
- Input:
  - Route `trackId` (string, required)
- Output:
  - `200 OK` with file content (`application/vnd.ms-excel`, `.xls`) when report is ready.
  - `409` when report is still pending.
  - `422` when report generation failed.
  - `404` when track ID does not exist/expired.
  - Output columns:
    - Product Name
    - Product Code
    - Stock Quantity
    - Image Count

### 4) Product Media on Paged Reads

- `GET /v1/api/Product` must resolve supported MinIO media for products with a product code when the media cache has no entry.
- The paged response `Media` collection is the same product-media contract used by the by-id and by-code reads.
- A successful resolution is cached for subsequent list/detail reads; products with no media remain valid responses with an empty `Media` collection.

### 5) Payment-Type (Sale-Type) Filtering on Paged Reads

- `GET /v1/api/Product` accepts an optional, repeatable `saleTypeIds` query parameter (`Guid` values, e.g. `?saleTypeIds=<id1>&saleTypeIds=<id2>`).
- When one or more `saleTypeIds` are supplied, a product is included only if at least one entry in its `Prices[]` collection has a `SaleTypeId` matching one of the requested ids. Omitting the parameter (or sending an empty list) applies no sale-type filtering, matching prior behavior.
- This filter is implemented identically in both `IProductRepository` implementations: `CachedProductRepository` (SepidarRest/production, backed by `CatalogDataCache`) and `DirectProductRepository` (SepidarDB).
- `GET /v1/api/SaleType` is `[AllowAnonymous]` and is the storefront's source for real, currently-registered sale types (id + title, e.g. نقدی / یک‌ماهه) to populate this filter's UI options. Consumers must filter the response to `isAvailable == true` themselves; the endpoint does not filter server-side.

## Existing Rules

- Public API does not leak provider/internal identifiers.
- Product queries return all products without implicit filtering by `IsActive`, `IsSellable`, or `ItemType`.
- Products without prices are returned with empty `Prices` and `MinPrice`/`MaxPrice` as `null`.
- In `SepidarDB` provider mode, product stock in `ProductDto` must be resolved from `INV.ItemStockSummary`:
  - when `stockId` is provided by caller, return stock for that warehouse only,
  - when `stockId` is not provided, return sum of quantities across all warehouses for the item.
- In `SepidarDB` provider mode, product selling price in `ProductDto` must be resolved only from `SLS.PriceNoteItem` rows:
  - the most recent `PriceNoteItem` per item+sale-type is the current price; a price note is not scoped to the fiscal year it was entered in, so a note from an earlier fiscal year is still valid until a newer one replaces it,
  - when `applyCurrentFiscalYear` is set, a note dated after the current fiscal year's end (not yet in effect) is excluded; there is no lower bound,
  - `INV.InventoryReceiptItem` (purchase/receipt cost) must never be used as a selling-price candidate - it records what the store paid a supplier, not a customer sale price. (Fixed 2026-09-09: this table was previously merged in as a "selling-price candidate" whenever no `PriceNoteItem` matched the then-strict current-fiscal-year window, which silently sold items at their purchase cost.)
  - `ConsumerFee`/`Prices` returned by Product APIs must expose a valid positive selling price when a `PriceNoteItem` row exists per the rules above, and otherwise correctly return no price rather than substituting one.

- Product visibility stays limited to active, sellable, goods items.
- Cached catalog data is a storefront/read-model optimization. It is not the authority for committing checkout inventory or price. `POST /v1/api/Catalog/CheckoutValidate` is the Catalog-owned authoritative path: it bypasses cache and reads SepidarGateway immediately before checkout. Its request includes item, requested quantity, sale type, and unit; its response returns final availability, price, tax, currency, and stock assignment. If the provider read fails, it returns a non-authoritative response so Basket fails closed before order/payment creation.

## Change Tracking Integration Event Contract

- When `CT:Enabled=true`, SQL Server Change Tracking observes `INV.Item` and `INV.ItemStockSummary` and triggers internal product-change events.
- The CT pipeline is registered and runs only in `SepidarDB` provider mode. `SepidarRest` never registers the CT hosted service or SQL Server CT provider, even when CT configuration keys are present.
- `CT:AutoEnable=true` enables database/table Change Tracking automatically. `CT:RetentionMinutes=1` and `CT:AutoCleanup=true` are required; no SQL Server CDC configuration, capture table, capture job, or CDC reader is used.
- SQL Server Express is supported because Change Tracking does not require SQL Server Agent.
- `INV.Item` current-row `Insert` triggers `CatalogProductCreatedIntegrationEvent`; current-row `Update` triggers `CatalogProductUpdatedIntegrationEvent` and `CatalogProductChangedIntegrationEvent`.
- `INV.ItemStockSummary` current-row `Insert` or `Update` with a positive current quantity triggers `CatalogProductBecameAvailableIntegrationEvent`. CT deliberately has no before-image, so this is an observed-current-availability signal rather than a zero-to-positive transition.
- Catalog CT handlers publish integration events to EventBus (RabbitMQ), with no direct dependency on external services.
- Event types:
  - `CatalogProductCreatedIntegrationEvent`
  - `CatalogProductUpdatedIntegrationEvent`
  - `CatalogProductBecameAvailableIntegrationEvent`
- Event payload media contract:
  - Both events include optional `ImageUrl` (first resolved product image URL from MinIO).
  - `ImageUrl` can be `null` when no image exists or media resolution fails.
- Event contract assembly (DLL):
  - `CatalogService.Contracts` located at `CatalogService/CatalogService.Contracts`
- Event auth contract:
  - Publisher attaches event auth token through EventBus `IEventAuthTokenProvider`.
  - Default implementation is provider-agnostic; current deployment uses OIDC client-credentials token.

## Last Updated

- 2026-05-13

- 2026-09-01
