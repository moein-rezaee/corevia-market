[فارسی](./changelog.fa.md)

# CatalogService Spec Changelog

## 0.9.37 (2026-10-27)
- **Reading one product by code no longer loads the whole catalog (SepidarDB).** `GET /v1/api/Product?code=...` used to read every item, every price note and every inventory row, build all products in memory and filter afterwards (about 2.2 s for 2,850 products, growing linearly with the catalog; tens of thousands of products would take far longer per change event). `IItemRepository.FindByCodeAsync` and `IPriceRepository.GetForItemsAsync` (default interface methods, so the REST provider is unchanged) now read only the items whose code contains the value, plus their inventory, configured stock-source value and prices, in a few indexed queries. A lookup that matches nothing, matches more than 25 items, or runs on a provider without the targeted methods keeps using the full read, so the normalized matching rules stay authoritative. Added tests. Bumped CatalogService release version to `1.2.47`.

## 0.9.36 (2026-10-27)
- **The paged product list now honors the `code` filter for SepidarDB.** `DirectProductRepository` applied only `maxPrice` and `saleTypeIds`; a request such as `GET /v1/api/Product?code=17100043` returned the first page of the whole catalog (`totalCount` 2850, codes starting at 10100007). corevia-sync reads a changed product that way (`CatalogProductProvider.GetProductAsync` picks the exact code from the page), so it never found the product, treated it as absent and dropped every real-time product-change event: price, stock and title changes reached WooCommerce only with the next batch. The filter now keeps products whose normalized code contains the normalized value (same rule as the cached repository). Other filters are unchanged. Bumped CatalogService release version to `1.2.46`.

## 0.9.35 (2026-10-26)
- The `ItemStockSummary` Change Tracking handler now publishes `CatalogProductChangedIntegrationEvent` for every stock change, including a product selling out (quantity 0), once per product per batch of changes. Before, it published only `CatalogProductBecameAvailable` and only for a positive quantity, and the sync consumes only the product-changed event, so stock changes (the most frequent real change) never reached WooCommerce until the next batch. `CatalogProductBecameAvailable` is unchanged.
- **Durable product-change events.** With the customer setting `CT:Outbox:Enabled` (Consul `ct/outbox/enabled`, default `false`) the Change Tracking handlers no longer publish `CatalogProductChangedIntegrationEvent` straight to the broker: they write one coalesced row per product to the shared CoreviaShared database (`CatalogOutbox.ProductChange`, created on first use with the `COREVIA_SHARED_SQLSERVER_*` secret keys, falling back to the main SQL host and credentials) and `ProductChangeOutboxPublisherHostedService` delivers it with retry and backoff (2 s .. 5 min); a row is deleted only after the broker accepted the event. A database error while recording leaves the handler loop, so the Change Tracking position is not moved past an unrecorded change. Without the setting the previous direct publish is kept.
- **Feed gap detection (report only).** A decorator of the kit's Change Tracking reader stores the last poll time per entity type in `CatalogOutbox.PollState`; if the poller was stopped or stalled for longer than `CT:RetentionMinutes` plus 15 s (a restart, a deployment, a database outage), a warning is logged. Nothing is triggered: the consumers' scheduled batch is the safety valve and runs only on its schedule and as the initial load.
- **Stock in a custom table.** When `ServiceProvider:SepidarDb:StockSourceField` is configured (ItPaj: `INV.ItemPropertyAmount.PropertyAmount7`), that table is what changes when stock changes, so it is tracked as entity type `StockSource` (primary key `<Table>ID` unless `CT:StockSource:PrimaryKey`; item column from `StockSourceItemIdColumn`); `CT:EntityTypes:StockSource=false` opts out. Before, a customer with a custom stock table had no event for any stock change, because only `INV.ItemStockSummary` was tracked. This makes the service enable Change Tracking on that table of the accounting database, like it already does for `INV.Item` and `INV.ItemStockSummary`.
- **Price changes (opt-in).** `CT:EntityTypes:PriceNoteItem` (default `false`) tracks `SLS.PriceNoteItem` and announces the product of every changed price row. Enabling it makes Change Tracking be enabled on that table, so the mapping is registered only when the setting is explicitly `true` (the kit treats an unconfigured entity type as enabled). Title changes are tracked through `INV.Item`.
- Repaired the Catalog test project (stale repository stub and query arguments, missing `using Xunit`) and added tests for the handler. Bumped CatalogService release version to `1.2.45`.

## 0.9.34 (2026-10-24)

- Added the `ProductMedia:Enabled` switch (Consul `product-media/enabled`, default `true`). When it is `false`, `ProductMediaResolver`, the Change Tracking handlers, the product list and the media warmup never call MinIO and every product has an empty media list. The default MinIO host (`http://minio:9000`) does not exist for customers without an image store; each product-list page then waited up to 15 s per product, and failures were not cached, so the product read that the Sync snapshot depends on was slow and logged ~1400 "Failed to resolve product images" warnings every few minutes.
- Bumped CatalogService release version to `1.2.44`.

## 0.9.33 (2026-10-06)

- Made the configurable SepidarDB stock-source path compile by validating and initializing the configured field, table, and item-id column directly from the options.
- Documented the optional-source contract: only a valid numeric value (including zero) is authoritative; a missing item or blank/non-convertible value is marked unavailable so WooCommerce price and stock remain unchanged. With the feature unconfigured, historical stock calculation is preserved.
- Bumped CatalogService release version to `1.2.43`.

## 0.9.32 (2026-09-30)

- **Added a customer-scoped stock-quantity source override: `SepidarDb:StockSourceField`.** One generic rule for reading item stock, not a per-customer branch: when unset (default), behavior is unchanged (quantity computed from `FMK.ItemStockSummary`/`INV` receipt+delivery ledgers, exactly as before). When set to a column name on `FMK.Item` (a Sepidar generic/user-defined field, e.g. a customer's own `PropertyAmount7`), that column's raw value is read verbatim instead and used as the item's `TotalInventory` everywhere `SepidarDbItemRepository` resolves stock (`GetAllAsync`, `GetPagedAsync`, `GetByIdAsync`, `GetByCodeAsync`, and the post-write read after `CreateAsync`/`UpdateAsync`). Applies only to the `SepidarDB` provider (`SepidarDbItemRepository`) - `SepidarRest`'s `TotalInventory` comes directly from Sepidar's own REST response and is unaffected. The configured field name is validated against `^[A-Za-z_][A-Za-z0-9_]*$` at startup (fails loudly, not silently) before ever being spliced into the raw SQL that reads it, since it names a column identifier and cannot be passed as a query parameter.
- **Fixed a real config-wiring bug found while implementing the above**: `SepidarDbOptions` (`CommandTimeoutSeconds`, and now `StockSourceField`) was bound from the Consul section `SepidarDb` (root), but the actual customer convention - and this file's own `appsettings.example.json` contract - puts these keys under `ServiceProvider:SepidarDb` (matching `SepidarDbRetryOptions`, which already binds correctly from there). ItPaj's configured `service-provider/sepidar-db/command-timeout-seconds: 300` was silently never applied; the code always fell back to the 30s default. Fixed by binding both sections (root first, then `ServiceProvider:SepidarDb` overriding it), so existing profiles that happened to use the root path keep working and the documented/real convention now actually takes effect.
- Bumped CatalogService release version to `1.2.41`.

## 0.9.31 (2026-09-18)

- Implemented the storefront's payment-type ("نوع پرداخت") filter end-to-end, closing the gap tracked as a two-repository known issue in [nikplus-sepidar-integration-incident-roadmap.md](../../../docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.md) (Phase 15 / `DEC-N013`).
- `GET v1/api/Product` now accepts an optional `saleTypeIds` (repeated `Guid`) query parameter. A product is included when it has at least one `Prices[]` entry whose `SaleTypeId` matches a requested id. `ProductFilter`, `GetProductsPagedQuery`, and both `IProductRepository` implementations (`CachedProductRepository` — the active SepidarRest/production path — and `DirectProductRepository` — the SepidarDB path) were updated. Omitting the parameter returns all products, unchanged from previous behavior.
- `GET v1/api/SaleType` is now `[AllowAnonymous]` (was `[Authorize(Policy = "CatalogReadAccess")]`). The storefront needs the real registered sale-type list (نقدی / یک‌ماهه) to populate this filter's options before the customer logs in; sale-type titles carry no customer/sensitive data. The rest of `SaleTypeController` (create/update/delete, single-item read) remains policy-gated.
- Fixed a dormant bug found while touching this code: `DirectProductRepository.BuildProduct` left `ProductPrice.SaleType` as `string.Empty` (`// TODO: باید از SaleType repository بگیریم`). This path is not active in production today (`DefaultProvider` is `SepidarRest`, which uses `CachedProductRepository`/`CatalogDataCache` — already correct), but it would have shipped this exact same empty-label bug the day `SepidarDB` is ever selected. Fixed by injecting `ISaleTypeRepository` and resolving titles the same way `CatalogDataCache.FetchProductsAsync` already does.
- Bumped CatalogService release version to `1.2.40`.

## 0.9.30 (2026-09-17)

- Preventive: added the `RABBITMQ_HOST`/`RABBITMQ_PORT`/`RABBITMQ_USERNAME`/`RABBITMQ_PASSWORD` template to `.env`. This service has `EventBus:Enabled=true` (only `ConsumerEnabled=false`), and the same missing-`RABBITMQ_HOST` bug (discovered on InvoiceService; details in [nikplus-sepidar-integration-incident-roadmap.md](../../../docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.md)) was also present on the event-publish path.
- **Open item:** the real `RABBITMQ_PASSWORD` value must still be written to Vault (`nikplus/online-shop/prd/catalog-service`); this write was correctly blocked by this agent's safety policy and needs operator confirmation/execution.
- Bumped CatalogService release version to `1.2.39`.

## 0.9.29 (2026-09-17)

- Fixed a production crash-loop bug: moved the `AddCatalogCT` (Corevia Kit Change Tracking) call from outside the provider-selection branch into the `SepidarDB` branch. It previously ran unconditionally regardless of provider; on `srv-nikplus-155`, which uses `SepidarRest` with no CT-dedicated SQL Server, it crashed with a `SqlException`, and because `HostOptions.BackgroundServiceExceptionBehavior = StopHost`, the whole process died (observed RestartCount: 1220+).
- Root cause and production evidence are recorded in [nikplus-sepidar-integration-incident-roadmap.md](../../../docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.md).
- Bumped CatalogService release version to `1.2.38`.

## 0.9.28 (2026-09-16)

- Replaced Catalog's SQL Server CDC pipeline with the independent Corevia Kit Change Tracking pipeline for `INV.Item` and `INV.ItemStockSummary`.
- CT auto-enables only the required database/table tracking, retains changes for one minute with auto-cleanup, and never creates a CDC capture instance or SQL Agent job.
- Preserved Catalog integration-event types using current-row values. A positive current `ItemStockSummary` change emits the availability signal because CT intentionally has no before-image.
- Bumped CatalogService release version to `1.2.35`.

## 0.9.27 (2026-09-16)

- Reissued the immutable Windows package as `1.2.34`: the already-published `1.2.33` archive contained an older `1.2.32` executable despite its package label. No Catalog behavior changed.
- Bumped CatalogService release metadata to `1.2.34` so deployed binary and package versions remain verifiable.

## 0.9.26 (2026-09-10)

- Populated `BrokerSellable` for catalog items so the broker no longer misclassifies the affected products as out of scope.
- Bumped CatalogService release version to `1.2.33`.

## 0.9.25 (2026-09-10)

- Fixed `SepidarDbPriceRepository.GetAllAsync`: removed the `INV.InventoryReceiptItem` selling-price fallback entirely (see the reverted `0.9.13` entry below) - a purchase receipt records what the store paid a supplier, never a customer sale price. `SLS.PriceNoteItem` is now the only selling-price source.
- Fixed the same method's fiscal-year filter: a price note is no longer required to be dated within the current fiscal year - it stays the item's current price (matching Sepidar's own accounting behavior, confirmed against Sepidar's own UI) until a newer note replaces it. Only notes dated after the current fiscal year's end (not yet in effect) are excluded; there is no lower bound.
- Found live on SKU 20491376/86/96/406: the combination of both bugs above caused a real, correctly-priced item (32,000,000 IRR, priced in fiscal year 1404) to sell at roughly half that (15,700,000 IRR, its purchase-receipt cost) once its real price note fell outside the then-strict fiscal-year filter.
- Fixed two pre-existing compile errors on `develop`, unrelated to the above (found while verifying this fix builds): `CheckoutValidateQueryHandler.LoadValidationDataAsync`'s non-live branch was calling `IItemRepository.GetAllAsync`/`IPriceRepository.GetAllAsync` without their required `applyCurrentFiscalYear` argument, and `CatalogService.Api.csproj` was missing the `Microsoft.Extensions.Hosting.WindowsServices` package `Program.cs`'s `UseWindowsService()` call needs (same class of gap as InvoiceService's `0.4.20` fix).
- Bumped CatalogService release version to `1.2.32`.

## 1.2.28 (2026-08-25)

## 0.9.24 (2026-09-06)
- Product cache reads now fetch independent Sepidar sources concurrently, while concurrent cold-cache and warmup reads share one in-flight fetch per resource.
- Increased the Sepidar client fallback timeout to 120 seconds.
- Bumped CatalogService release version to `1.2.31`.

## 0.9.23 (2026-09-05)
- Increased the authenticated Sepidar catalog client timeout from 30 to 60 seconds so slow item feeds are not canceled prematurely.
- Bumped CatalogService release version to `1.2.30`.

## 0.9.22 (2026-09-01)
- Paged product reads now resolve product media on a cold cache miss, preventing valid MinIO images from being hidden in product cards until a detail read or background warmup occurs.
- Added a regression test for media resolution in `GetProductsPagedQueryHandler`.
- Bumped CatalogService release version to `1.2.29`.

## 0.9.21 (2026-07-30)
- Restored the general Sepidar client timeout to 30 seconds so cold caches and scheduled full-list refreshes can complete.
- Added the Consul-backed `CheckoutValidation:LiveTimeoutSeconds` boundary so only the provider-authoritative checkout attempt uses a two-second budget before falling back to healthy snapshots.
- Bumped CatalogService release version to `1.2.26`.

## 0.9.20 (2026-07-30)
- Applied the Consul-backed `Sepidar:TimeoutSeconds` value to the authenticated Sepidar HTTP client instead of silently using the framework default.
- Checkout validation now prefers a live Sepidar read and falls back to the bounded CDC/snapshot cache when the provider stalls, preventing retry-dependent `503` responses while retaining server-side stock and price validation.
- Price and stock caches now retain bounded last-known-good snapshots so checkout fallback remains available if a primary cache entry expires during a Sepidar outage.
- Bumped CatalogService release version to `1.2.25`.

## 0.9.19 (2026-07-30)
- Products below `ProductVisibility:MinimumStock` remain visible in paged/by-id/by-code reads and are ordered after available products.
- Live checkout validation treats stock below the configured threshold as unavailable, preventing low-stock products from being purchased through stale carts.
- Bumped CatalogService release version to `1.2.24`.

## 0.9.18 (2026-07-30)
- Attached the CatalogService container to the external `infra` Docker network so its internal `http://minio:9000` object-list endpoint resolves alongside the MinIO container.
- Restored product media discovery for arbitrary filenames without changing the public nginx `/minio/` delivery path.
- Bumped CatalogService release version to `1.2.23`.

## 0.9.17 (2026-07-30)
- Product media resolution now loads every supported image object under the product-code prefix, regardless of filename, URL-encodes object names, and versions both its cache key and public URL to invalidate old image lists/browser cache.
- Bumped CatalogService release version to `1.2.22`.

## 0.9.16 (2026-07-28)

- Added the temporary storefront visibility rule: only products with stock greater than or equal to `5` are returned by paged and by-id/by-code product reads.
- The minimum stock is loaded from the CatalogService Consul key `product-visibility/minimum-stock`, with a local default of `5`.
- Bumped CatalogService release version to `1.2.21`.

## 0.9.15 (2026-07-22)

- Lowered code-level fallback TTLs for stock and catalog snapshots to five minutes, keeping freshness safe when central configuration is unavailable.
- Bumped CatalogService release version to `1.2.20`.

## 0.9.14 (2026-07-22)

- Reduced the production catalog stock/list snapshot and stock warmup intervals to five minutes so storefront availability catches Sepidar inventory changes promptly.
- Bumped CatalogService release version to `1.2.19`.

## 0.9.13 (2026-07-21)

- Upgraded the existing `POST /v1/api/Catalog/CheckoutValidate` endpoint to an authoritative, non-cached SepidarGateway validation path.
- Checkout validation now accepts sale type/unit and returns the final price, tax, currency, available quantity, and stock assignment used by BasketService.
- Bumped CatalogService release version to `1.2.18`.

## 0.9.12 (2026-07-21)

- Tuned the non-paged approximately 7,000-item Sepidar read model: item and derived-product refreshes now run every five minutes instead of every minute.
- Reduced item/product fallback snapshot lifetime from sixty to fifteen minutes; snapshots remain storefront-only and cannot authorize checkout.
- Bumped CatalogService release version to `1.2.17`.

## 0.9.11 (2026-07-06)

- Fixed SQL Server Express Change Tracking startup by reading database enablement from `sys.change_tracking_databases`; Catalog no longer stops because of the invalid `is_change_tracking_on` column query.

## 1.2.14 (2026-05-14)

- Added SepidarDB resilience infrastructure for transient database connectivity failures:
  - Service startup blocks until SQL Server is reachable when `ServiceProvider:DefaultProvider=SepidarDB`.
  - All repository operations (Item, Unit, Currency, SaleType, Stock, Price) retry indefinitely on DB unavailability with configurable retry delay (default 5s).
  - Retry attempts logged selectively (`LogEveryAttempts` default 5) to prevent log spam while maintaining observability.
  - Configuration options: `SepidarDb:Retry:RetryDelaySeconds` and `SepidarDb:Retry:LogEveryAttempts` in appsettings.json.
- This change ensures catalog operations continue automatically after transient DB outages without service restart.

## 0.9.13 (2026-05-13)

- **Reverted 2026-09-10** (see `0.9.25` below) - the two lines this replaced described using `INV.InventoryReceiptItem` (purchase/receipt cost from a supplier) as a selling-price candidate. That is wrong: it is not a customer sale price, and it silently overrode the real `SLS.PriceNoteItem` price whenever that note fell outside a fiscal-year filter that has also since been corrected. Do not reintroduce this.

## 0.9.12 (2026-05-12)

- Removed implicit product visibility filters (`IsActive`, `IsSellable`, `ItemType`) from product queries so the full catalog is returned to consumers.
- Products without price rows are now included with empty `Prices` and `MinPrice`/`MaxPrice` set to `null`.

## 0.9.11 (2026-05-12)

- In `SepidarDB` mode, product price resolution now always includes aggregated selling prices from `SLS.InvoiceItem` (`MAX(Fee)` per item, `Fee > 0`) alongside existing `PriceNoteItem` rows.
- This guarantees `ProductDto.ConsumerFee` / `Prices` include a valid sales-derived candidate whenever a product has valid sales rows, keeping WooSync selling-price resolution aligned with Sepidar sales documents.

## 0.9.10 (2026-05-09)

- In `SepidarDB` mode, added optional `stockId` behavior for `GET /v1/api/Product` and `GET /v1/api/Product/ByCode/{code}`:
  - when `stockId` is provided, return inventory from that warehouse only,
  - when `stockId` is omitted, return summed inventory across all warehouses.

## 0.9.9 (2026-04-22)

- Fixed `CatalogService.Infrastructure.SepidarRest` DI wiring by importing the shared `ServiceDiscoveryExtension` namespace so `ResolveBaseUrlOrThrow(...)` resolves during publish/build.
- Bumped CatalogService release version to `1.2.10` in both the API project file and the real runtime `.env` version key to keep release tracking aligned.

## 0.9.8 (2026-04-14)

- Completed CatalogService runtime provisioning on target environment:
  - Consul KV read for `nikplus/online-shop/prd/catalog-service` verified with `200`.
  - Vault read for `kv/data/nikplus/online-shop/prd/catalog-service` verified with `200`.
  - discovery registration verified with `passing`.
  - canonical discovery identifiers verified:
    - `ServiceID=nikplus-prd-online-shop-catalog-service-5267`
    - `CheckID=service:nikplus-prd-online-shop-catalog-service-5267`
    - `Check.Name=catalog-service-health`
- Removed `product-media-public-base-url` from Consul app-config to enforce zero direct `base-url` keys under catalog prefix.

## 0.9.7 (2026-04-14)

- Started CatalogService runtime migration alignment with centralized provider governance:
  - cleaned repository `.env` to bootstrap/provider keys plus compatibility fallback URLs.
  - added `ServiceDiscovery:Services` defaults (`Sepidar`, `Identity`) in appsettings.
  - updated `deploy:catalog-service` CI job to inject shared provider keys and derive `.../catalog-service` Consul/Vault suffixes.
- Added CatalogService-specific runtime migration checklist docs:
  - `CatalogService/docs/RUNTIME_MIGRATION_CHECKLIST.md`
  - `CatalogService/docs/RUNTIME_MIGRATION_CHECKLIST.fa.md`
- Runtime evidence snapshot on 2026-04-14 UTC:
  - service root/health reachable from container (`200`),
  - Consul KV read for catalog prefix returned `404`,
  - Vault read returned `403`,
  - discovery passing list for `catalog-service` returned empty.

## 0.9.6 (2026-04-12)

- Migrated API startup bootstrap to `ConfigLoaderExtension` so centralized Consul/Vault values load before option binding.
- Discovery-first downstream resolution remains the primary contract; direct base URL values are fallback-only when discovery/provider is unavailable.

## 0.9.5 (2026-04-07)

- Enabled existing CDC keys in runtime `.env` for local test profile:
  - `CDC__Enabled=true`
  - `CDC__AutoEnableCDC=true`
- Kept configuration model unchanged (no new CDC-specific config section added).
- Added real SQL Server CDC reader in shared `CDCExtension` and auto-wired it when SQL Server env connection is present.

## 0.9.4 (2026-04-07)

- Made CDC integration-event registration provider-agnostic: Catalog now wires CDC for both `SepidarRest` and `SepidarDB` modes.
- Preserved provider isolation rule: CDC publishes Catalog integration events to EventBus without direct dependency on external notification services.

## 0.9.3 (2026-04-06)

- Extended CDC integration event payloads (`CatalogProductCreatedIntegrationEvent`, `CatalogProductBecameAvailableIntegrationEvent`) with optional `ImageUrl`.
- Catalog CDC handler now resolves first product image from MinIO (cache-first, then remote resolve) and attaches it to published events.

## 0.9.2 (2026-04-05)

- Added EventBus event-auth token issuing through pluggable `IEventAuthTokenProvider`.
- Moved OIDC token acquisition logic into shared `ServiceAuthExtension`; CatalogService now only wires the extension.

## 0.9.1 (2026-04-05)

- Moved catalog integration event contracts into `CatalogService/CatalogService.Contracts` (Catalog-owned DLL).
- Removed dependency on shared `CatalogEvents` project and kept event publish contract unchanged.

## 0.9.0 (2026-04-05)

- Added CDC-based product change integration events on EventBus (RabbitMQ): created and became-available.
- Enforced no direct dependency from CatalogService to external notification providers.

## 0.8.0 (2026-02-25)

- Fixed async without-image Excel background job to resolve `IMediator` from a scoped provider, preventing root-provider scoped DI failures.
- Added `MINIO_INTERNAL_BASE_URL` to runtime env contract for stable internal media resolve in report generation.

## 0.7.0 (2026-02-24)

- Converted `GET /v1/api/Product/WithoutImageExcel` to asynchronous tracked workflow with optional `trackId`.
- Added report download endpoint: `GET /v1/api/Product/WithoutImageExcel/Download/{trackId}`.
- Added human-readable failed/pending/success states for report generation.
- Removed unresolved candidate cap in remote media resolve for without-image report to avoid false zero-image classification.

## 0.6.0 (2026-02-24)

- Hardened `GET /v1/api/Product/WithoutImageExcel` to avoid long blocking under MinIO/network timeouts.
- Changed authorization of `GET /v1/api/Product/WithoutImageExcel` from generic authenticated access to `CatalogServiceAccess` policy.

## 0.5.0 (2026-02-24)

- Added `GET /v1/api/Product/ByCode/{code}` for product lookup by code.
- Added `GET /v1/api/Product/WithoutImageExcel` for exporting products without image as Excel (`.xls`).
- Added response contract and acceptance scenarios for both endpoints.

## 0.4.0 (2026-02-18)

- Fixed product media bucket resolution (`nik-plus`) so detail API can return full image gallery.
- Kept out-of-stock items at the end of lists while preserving requested sort order.

## 0.3.0 (2026-02-17)

- Replaced generic baseline with service-logic aware spec content.
- Added explicit responsibility/dependency/negative-scenario contract notes.

## 0.2.0 (2026-02-17)

- Completed service-level baseline specs (`overview`, `contracts`, `acceptance`).

## 0.1.0

- Initial service-level spec baseline.

## 0.9.6 (2026-04-07)

- Corrected availability CDC source to warehouse stock summary changes:
  - `CatalogProductCreatedIntegrationEvent` remains sourced from `INV.Item` inserts.
  - `CatalogProductBecameAvailableIntegrationEvent` is now sourced from `INV.ItemStockSummary` quantity transitions (`<=0` to `>0`) per warehouse (`StockRef`).
- Added a dedicated CDC handler for `ItemStockSummary` and registered its CDC mapping/provider-agnostic wiring.
