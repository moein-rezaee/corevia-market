[فارسی](./changelog.fa.md)

# OrderService Spec Changelog

## 1.2.48 (2026-11-05)
- A pre-invoice created in SepidarDB now carries the customer's address: `SLS.Quotation.PartyAddressRef` is the customer's main address (`GNR.PartyAddress`, main first, then the lowest id). Before it was empty, so the "آدرس" box of the pre-invoice was blank. A customer without an address keeps it empty. Bumped OrderService release version to `1.2.48`.

## 1.2.47 (2026-11-04)
- New customer setting `ServiceProvider:SepidarDb:QuotationNoteInExtraData` (Consul `service-provider/sepidar-db/quotation-note-in-extra-data`, default `false` = unchanged). On a SepidarDB customer it writes the pre-invoice description as the "توضیحات" of the pre-invoice's "اطلاعات تکمیلی" tab, which Sepidar stores as the `Note` of an `FMK.ExtraData` row (entity type `SG.Sales.InvoiceManagement.Common.DsQuotation`, `EntityRef` = the quotation id, id from the Sepidar id generator), in the same transaction as the quotation; nothing is written on the quotation lines then. Before, the description went to the first line's description column, where Sepidar's own screen does not show it as the pre-invoice description. Bumped OrderService release version to `1.2.47`.

## 1.2.46 (2026-11-03)
- SepidarDB: each quotation line is registered for its warehouse. The line's own `stockId` (else the order's) is written to `SLS.QuotationItem.StockRef`; it may be a plain Sepidar stock id (for example `1`, the customer's accounting warehouse that sync sends) as well as a business id. Before, only a business-id GUID was understood, so a pre-invoice created by sync had no warehouse on its lines. Bumped OrderService release version to `1.2.46`.

## 1.2.45 (2026-11-01)
- Declared the `QuotationCommissionBroker:RequireWooGatewayMarker` key (Consul `quotation-commission-broker/require-woo-gateway-marker`) in `appsettings.example.json`. The installer validates every customer Consul key against this file, and the key introduced in 1.2.44 was missing, so the customer pipeline of any profile that sets it failed. No behavior change. Bumped OrderService release version to `1.2.45`.

## 1.2.44 (2026-10-31)
- When an order creates a customer in CustomerService, the national id from the order is now sent as well (it was dropped, so the Sepidar party had no national code). The address, city, province and postal code were already sent. New optional `QuotationCommissionBroker:RequireWooGatewayMarker` (Consul `quotation-commission-broker/require-woo-gateway-marker`, default `true` = unchanged): when `false`, the configured intermediary row is written on every quotation created through this service, independent of the description marker, the receipt flow and the payment gateway. Bumped OrderService release version to `1.2.44`.

## 1.2.43 (2026-10-27)

- Fixed an endless re-publish loop in the Woo quotation outbox. The publisher deleted each outbox row right after publishing it, while the read-only reconciliation pass re-inserted every Woo quotation of the last `ReconciliationLookbackHours` (24 h) that had no outbox row, so every pass (2 min) treated the already published ones as "missed" and published `WooQuotationCreated` for all of them again (on ItPaj 43 quotations, over 5,700 duplicate events in four and a half hours). The outbox table now has a nullable `PublishedAt` column (added automatically to an existing table); the publisher only reads rows with `PublishedAt` null and stamps it on success; reconciliation purges published rows once they are older than the lookback window plus 2 hours, so nothing is re-published and the table stays bounded. Each quotation event is now published once (plus retries only on failure). Bumped OrderService release version to `1.2.43`.

## 1.2.42 (2026-10-26)

- Customer lookups by national id, customer code, e-mail and first/last name now send `exact=true` to `GET /v1/api/Customer/Paged`, so CustomerService answers with a direct equality lookup in SQL instead of loading and filtering every customer. The lookups were already verified for an exact match on the response; only the way the candidates are fetched changed. Which fields are used and in which order is still the customer's own lookup policy (for example national id only for ItPaj). Bumped OrderService release version to `1.2.42`.

## 1.2.41 (2026-10-20)

- Registered the event-authentication providers in `OrderService.Api` (`AddServiceEventAuth()` before `AddEventBusExtension`, the same registration InvoiceService and CatalogService use). Without them, enabling `EventBus:AuthEnabled` with `ServiceAuth:EventAuthEnabled` made every publish fail with `EventBus authentication token was empty`, because no `IEventAuthTokenProvider` existed, so the Woo quotation outbox stopped publishing (`EventBus circuit is open`). With the default settings (authentication off) behavior is unchanged. With `event-auth-enabled` and `service-auth/scope` set, events now carry a token requested through the `order-service` Identity client (scope `event.publish`, IdentityService `1.0.51`).
- Verification pending: local build is not possible on the authoring workstation (Nexus restore returns 401); build and tests run in the pipeline.

## 1.2.40 (2026-10-20)

- Declared the event-authentication settings in `appsettings.example.json` so a customer profile can enable them: `EventBus:AuthEnabled`, `EventBus:RequireAuthToken`, `ServiceAuth:EventAuthEnabled` and `ServiceAuth:Scope`. Defaults are unchanged (authentication off), so other customers see no behavior change. With them enabled and the `event.publish` scope on the `order-service` Identity client (IdentityService `1.0.51`), `WooQuotationCreated` and `OrderCreated` are published with an authenticated token like CatalogService does, instead of InvoiceService re-publishing tokenless events. No runtime code changed.
- Verification pending: local build is not possible on the authoring workstation (Nexus restore returns 401); build and tests run in the pipeline.

## 1.2.39 (2026-10-19)

- Quotation expiry is now configurable per customer: new `ServiceProvider:SepidarDb:QuotationExpirationDays` (Consul `service-provider/sepidar-db/quotation-expiration-days`) sets `SLS.Quotation.ExpirationDate` as the document date plus N days. The default stays 30, so other customers are unchanged; ItPaj sets 5. Previously the 30 days were hard-coded in `SepidarDbOrderRepository`.
- Added `QuotationExpirationOptionsTests` and the key to `appsettings.example.json`.
- Verification pending: local build is not possible (NuGet restore from Nexus returns 401 on the authoring workstation), so build and tests run only in the pipeline.

## 1.2.38 (2026-10-19)

- Fixed `Invalid column name 'Description'` on SepidarDB: `SLS.Quotation` has no header description column (verified on the ItPaj production database; only `SLS.QuotationItem.Description`, `nvarchar(255)`, exists), so the header column mapping was removed. The pre-invoice description, including the `GATEWAY` / `PAYMENT_CAPTURED` / `TRANSACTION_ID` markers, is now persisted on the first quotation line (lowest `RowId`) and read back from it. A quotation always has at least one line.
- New `QuotationHeaderDescription` helper: the header text is written first, followed by the line's own description after ` | ` when it has one, bounded to 255 characters, so the markers are never truncated away.
- Quotation INSERT, `QuotationMapper` read-back, `SepidarDbQuotationCommissionBrokerRegistrar` (intermediary `10007` decision) and `WooQuotationOutboxReconciliationHostedService` (marker lookup) now use the first-line description. The outbox event still carries the header description supplied on the request.
- Added `QuotationHeaderDescriptionTests`.
- Verification pending: local build is not possible (NuGet restore from Nexus returns 401 on the authoring workstation), so build and tests run only in the pipeline. Customer runtime acceptance is pending.

## 1.2.37 (2026-10-19)

- OrderService now creates the Corevia-owned `CoreviaShared` SQL Server database (recovery model `SIMPLE`) and its `WooOutbox` schema/table itself, the same way IdentityService bootstraps its own database. A new `CoreviaSharedDatabaseInitializer` hosted service runs before the outbox publisher and reconciliation services; `QuotationEventOutboxStore.EnsureDatabaseAsync` connects to `master` with the `COREVIA_SHARED_SQLSERVER_*` login, creates the database only when missing, and is idempotent and cached per process. `EnsureTableAsync` now calls it first, so a fresh customer install needs no manual provisioning. An initialization failure is logged and retried on the next quotation write instead of stopping the service.
- Found on the ItPaj production Sepidar database: `SLS.Quotation` has no header `Description` column (only `SLS.QuotationItem` does), while the SepidarDB provider maps one. Quotation INSERT, broker registration and outbox reconciliation therefore fail with `Invalid column name 'Description'`. Not fixed in this version; the storage location for the pre-invoice description is pending a decision.
- Verification pending: the required .NET SDK is not available on the authoring workstation, so build and tests run only in the pipeline. The source has not been deployed.

## 1.2.36 (2026-10-16)

- Added backward-compatible handling of the legacy `notes` JSON field as the quotation `description`, preserving payment/gateway markers from older sync clients. Canonical `description` remains authoritative.

## 1.2.35 (2026-10-12)

- Added strict resolution for explicitly supplied upstream `ProductCode` before customer creation or quotation persistence. Unknown/inactive codes fail with 400; Catalog outages or incomplete mappings fail with 502; raw codes are never persisted. Omitted `ProductCode` preserves legacy `ItemId` behavior.
- Verification pending: local .NET tests could not start because the required .NET 9.0.101 SDK is absent; only .NET 8.0.423 is installed. The source has not been merged or deployed.

## 1.2.34 (2026-10-03)

- Added customer-scoped quotation SaleType configuration for SepidarDB. When configured, it sets the quotation header SaleTypeRef independently of the sale types carried by individual WooCommerce lines.

## 1.2.33 (2026-10-02)

- Added customer-scoped Consul-first configuration for Woo quotation intermediary and sale-share persistence. The broker row is committed atomically with the Sepidar quotation; missing or ambiguous broker mapping fails closed.

## 1.2.31 (2026-09-18)

- Removed a live, committed `CONSUL_HTTP_TOKEN`/`VAULT_TOKEN` value from the tracked `.env` file. These are samples/templates only; real values are injected at deploy time from GitLab CI/CD variables like every other service. Rotation of the exposed tokens was explicitly not required per the repository owner's decision.

## 1.2.30 (2026-09-16)

- Removed the dormant CDC management endpoint and its unused CDC runtime configuration. OrderService does not enable or operate SQL Server CDC.

## 0.5.17 (2026-09-15)

- Bumped OrderService runtime metadata to `1.2.29` so the Windows package
  includes the shared bounded file logger used by native Corevia services.

## 0.5.15 (2026-07-31)

## 0.5.16 (2026-07-21)
- Reduced Sepidar-to-WooCommerce item synchronization frequency from one minute to five minutes to limit upstream and server load while keeping storefront data periodically refreshed.
- Bumped OrderService runtime version metadata to `1.2.25`.

## 0.5.15 (2026-07-11)
- Added a reverse cache index from synced Sepidar quotation id to the local async checkout order id.
- Successful quotation close/unclose operations now write through both the local profile projection and the Sepidar list/snapshot cache; profile reads remain correct even for older orders whose reverse index is missing, because list reconciliation self-heals it.
- Bumped OrderService runtime version metadata to `1.2.24`.

- Preserved an intentionally empty `StockId` for multi-warehouse upstream orders and omitted `StockRef` from Sepidar quotation items instead of rejecting the order.
- Bumped OrderService runtime version metadata to `1.2.28`.

## 0.5.14 (2026-07-01)

- Stored direct Sepidar quotation dates without a time component so sync-created records do not block same-day manual quotation entry.
- Populated all quotation and quotation-item monetary components with explicit values, including zero for absent optional amounts, so Sepidar computes and displays net price.
- Bumped OrderService runtime version metadata to `1.2.17`.

## 0.5.13 (2026-06-28)

- Catalog product verification now uses the configured `CatalogService:TimeoutSeconds` value instead of a hardcoded 30-second timeout.
- Bumped OrderService runtime version metadata to `1.2.16`.

## 0.5.12 (2026-06-02)

- Separated CustomerService lookup miss from provider failure during order creation.
- Confirmed lookup misses (`404` or successful empty result) may create a customer, while provider failures now fail order creation without calling customer create so upstream sync callers can retry.
- Bumped OrderService runtime version metadata to `1.2.14`.

## 0.5.11 (2026-05-31)

- Resolved upstream product codes/SKUs through Catalog product verification before SepidarDB persistence so sync-created order items use the Sepidar item business ID instead of the raw Woo/Catalog code.
- Bumped OrderService runtime version metadata to `1.2.13`.

## 0.5.10 (2026-05-31)

- Ignored the Sepidar `SLS.QuotationItem.IsReadyForProductOrder` schema-variant property in EF mapping so order creation does not fail against databases that do not have that column.
- Bumped OrderService runtime version metadata to `1.2.12`.

## 0.5.9 (2026-05-29)

- Order creation now resolves or creates the customer via CustomerService when `CustomerId` is missing, using billing/customer info before persisting the order.
- Bumped OrderService runtime version metadata to `1.2.11`.

## 0.5.8 (2026-04-28)

- Fixed the unique-cache fallback identity sort key to use `DateTime.Ticks` instead of the non-existent `UtcTicks`, so the SepidarRest self-service order build compiles in CI again.
- Bumped OrderService runtime version metadata to `1.2.9`.

## 0.5.7 (2026-04-28)

- Order creation no longer hard-requires per-line `StockId` from Basket checkout; when missing, it resolves the default stock from Catalog defaults and uses that fallback for the created quotation.
- Bumped OrderService runtime version metadata to `1.2.8`.

## 0.5.6 (2026-04-28)

- Fixed the Sepidar quotation cache dedupe sort so nullable numeric `Number` ordering compiles and the self-service order listing can still page over the deduplicated cache.
- Bumped OrderService runtime version metadata to `1.2.7`.

## 0.5.5 (2026-04-28)

- Deduplicated cached Sepidar quotations before paginating `GET /v1/api/Me/Orders` so repeated upstream rows no longer inflate `TotalCount` or repeat page-one items across later pages.
- Bumped OrderService runtime version metadata to `1.2.6`.

## 0.5.4 (2026-04-23)

- Fixed phone-based customer resolution for `Me/Orders` and order creation so the resolver accepts the canonical `Customer/ByPhone` DTO response instead of assuming a paged wrapper only.

## 0.5.3 (2026-04-23)

- Kept `AddConfigLoaderExtension(...)` as the single bootstrap merge path for centralized Consul/Vault runtime values.
- Disabled SQL-backed optional persistence initialization in non-DB provider mode so `SepidarRest` startup no longer depends on SQL Server availability.

## 0.5.2 (2026-04-14)

- Migrated local runtime defaults to centralized bootstrap-only `.env` (Consul/Vault providers + fallback URLs only).
- Removed direct base URLs from `appsettings.json` and completed `ServiceDiscovery:Services` defaults for `Sepidar`, `Identity`, `Customer`, and `Catalog`.
- Synced OrderService Vault secret set with runtime-consumed keys (Redis/RabbitMQ/SQLServer/ServiceAuth env-style keys).
- Removed duplicate `AddEventBusExtension` registration from startup.
- Updated `deploy:order-service` CI job to inject shared centralized provider keys and derive service suffix paths (`.../order-service`).
- Added service-specific runtime migration checklist docs (`OrderService/docs/RUNTIME_MIGRATION_CHECKLIST.md` + `.fa.md`) with objective runtime evidence status.

## 0.5.1 (2026-04-12)

- Migrated API startup bootstrap to `ConfigLoaderExtension` so centralized Consul/Vault values are merged before option binding.
- Preserved discovery-first downstream URL resolution; environment/base URL values are fallback-only.

## 0.4.1 (2026-02-19)

- Made `BasketId` optional for order creation; idempotent dedup applies only when provided.

## 0.4.0 (2026-02-18)

- Added idempotent order creation guard keyed by `BasketId` to prevent duplicate Sepidar quotations on retries/timeouts.
- Plumbed `BasketId` through order repository contracts and providers.
- Used deterministic Sepidar quotation `GUID` based on `BasketId` for safer retry behavior.

## 0.3.0 (2026-02-17)

- Replaced generic baseline with service-logic aware spec content.
- Added explicit responsibility/dependency/negative-scenario contract notes.

## 0.2.0 (2026-02-17)

- Completed service-level baseline specs (`overview`, `contracts`, `acceptance`).

## 0.1.0

- Initial service-level spec baseline.
