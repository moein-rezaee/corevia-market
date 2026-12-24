[فارسی](./contracts.fa.md)

# OrderService Contracts Spec

The corrected Woo quotation-origin receipt contract is [cross-service spec](../../../docs/specs/woo-quotation-receipt-flow.md). No `OrderCreated` or financial event may publish before quotation transaction commit; rollback emits nothing. Existing generic `OrderCreated` is best-effort and is not a safe financial trigger. The Woo event requires one durable logical ID per customer/source order/quotation, retry with the same ID, and consumer idempotency under redelivery. This event flow is pending implementation and disabled by default.

## API Base

- `http://<host>:5271/v1/api`

## Core Contract Areas

- Create order from validated basket (optional `BasketId` for idempotency)
- Query user orders
- Status transitions

## Status And Error Contract

- Validation/business input errors: 400
- Unauthorized/forbidden: 401/403
- Not found: 404
- Business conflict: 409
- Not implemented (explicit): 501
- `SepidarRest` runtime mode must not fail startup due to missing SQL Server connectivity.
- Runtime config/secrets/discovery must be read from merged `IConfiguration` populated by centralized loader extensions, not from ad-hoc direct provider calls in service code.
- `Me/Orders` and phone-based order creation must resolve customers through the cache-backed `GET /v1/api/Customer/ByPhone/{phone}` contract.
- During rollout, the customer resolver must accept both the canonical direct customer DTO payload and the legacy paged-wrapper payload without returning false empty results.
- `GET /v1/api/Me/Orders` pagination must be based on unique quotations only; duplicate Sepidar cache rows for the same business order must not inflate `TotalCount` or repeat the same order across numbered pages.
- When Basket checkout cannot provide per-line `StockId` because checkout validation was temporarily unavailable, order creation must resolve and apply the default stock from Catalog defaults instead of rejecting the order up front.
- When the upstream order explicitly leaves `StockId` empty for multi-warehouse processing, OrderService must preserve the empty value and Sepidar quotation items must omit `StockRef` so Sepidar can resolve inventory across all warehouses.
- When `CustomerId` is omitted in order creation, OrderService must resolve or create the customer through CustomerService using billing/customer info, and proceed with the resolved business ID.
  - `POST /v1/api/Order` accepts optional `CustomerNationalId`, `CustomerCode`, and `CustomerLookupFields` (an ordered array of `NationalId`, `CustomerCode`, `Phone`, `Email`, `Name` tokens — see `OrderService.Domain.Ports.CustomerLookupFieldTokens`). When `CustomerLookupFields` is present, OrderService tries each listed field in that exact order (skipping any whose value is missing) and stops at the first exact match; when absent/empty, the legacy order (email, then phone) is preserved for backward compatibility.
  - Every candidate field lookup requires an exact match (case-insensitive, trimmed) against CustomerService's own paged search results, since that search is substring-based; more than one exact match for a field throws a traceable `CustomerResolutionException` (`*Ambiguous` code) instead of picking a result at random.
  - `CustomerNationalId` is expected pre-normalized to digits only (Persian/Arabic-Indic digits converted, non-digits stripped) by the caller; OrderService normalizes defensively again before querying.
- Customer lookup miss semantics are distinct from provider failure semantics:
  - a confirmed lookup miss (`404` or a successful empty result) can continue to customer creation when enough identity data exists,
  - CustomerService provider failures (`408`, `429`, `5xx`, timeout, network, auth/provider failure, or malformed response) must fail order creation and must not call customer creation.
- Customer creation failure after a lookup miss must fail order creation instead of returning `InvalidCustomerId` or creating a partial order.
- If `CustomerId` is missing and neither email nor phone is provided, order creation must return HTTP 400 with `InvalidCustomerIdentity`.
- If `CustomerId` is missing and customer first name is empty, OrderService must use a non-empty fallback (e.g., "Guest") when creating the customer.
- Direct Sepidar quotation item persistence must not require schema-variant columns that are absent from the target Sepidar database, including `SLS.QuotationItem.IsReadyForProductOrder`.
- Direct Sepidar quotation persistence must store `Date` as a date-only local value. A time component must not make a sync-created quotation sort after a manually entered quotation on the same Sepidar business date.
- Direct Sepidar quotation persistence must populate every monetary component (`Price`, `Discount`, `Addition`, `Tax`, and `Duty`) and its base-currency counterpart for both header and items. Nullable components must be stored as zero so Sepidar's computed `NetPrice` is not null.
- An upstream client may send optional `ProductCode` alongside legacy `ItemId`. When `ProductCode` is present, OrderService must resolve it through Catalog before customer creation or quotation persistence and store only the returned active Sepidar item business ID. A confirmed miss, inactive item, or blank code is rejected with HTTP 400; a Catalog outage or incomplete mapping returns HTTP 502. It must never fall back to persisting the raw code. When `ProductCode` is omitted, legacy `ItemId` behavior remains unchanged.
- Catalog product verification calls must use the configured `CatalogService:TimeoutSeconds` value rather than a hardcoded HTTP timeout, so customer-specific Sepidar product lookups can be tuned through centralized runtime config.
- `POST /v1/api/Order` accepts the canonical optional JSON field `description` (roadmap Feature 4): the caller's already-rendered final pre-invoice description text, written to Sepidar's Quotation document. For backward compatibility, legacy JSON field `notes` is accepted only when `description` is null/blank; when both are supplied, `description` wins. OrderService stores the resolved value verbatim (truncated to 255 chars, matching Sepidar's `Quotation.Description` column limit) and applies no discount/gateway logic of its own; null/empty preserves whatever a given order-creation path already does by default. This is honored only by the direct-SQL (`SepidarDB`) order-creation path used by WooCommerce/on-premise customers; the two SepidarRest-based paths (`SepidarOrderProvider`, `AsyncSepidarOrderRepository`, both specific to Nikplus's own online marketplace) accept-and-ignore it because that marketplace is never a destination of the WooCommerce sync pipeline in the first place, not because of any conflict — the Quotation's Description (this field) and the separate Sepidar Invoice document's own Description (which `InvoiceService`'s `InvoiceApprovedReceiptHandler` keyword-parses for POS/receipt execution mode) are unrelated fields on unrelated documents.
- `QuotationCommissionBroker` is a customer-scoped, non-secret runtime option loaded through the existing Consul-first `AddConfigLoaderExtension(...)` merge; no broker setting belongs in Vault. It defaults to disabled. `Enabled`, `BrokerPartyCode`, and `SalePortionPercent` control the behavior, and Consul changes take effect after OrderService restarts.
- `ServiceProvider:SepidarDb:QuotationSaleTypeId` is an optional customer-scoped Sepidar SaleType business ID. When set, it overrides the incoming order-level `SaleTypeId` and is written only to `SLS.Quotation.SaleTypeRef`; item-level sale types do not affect the quotation header or require a `SLS.QuotationItem` column. If unset, the existing request value/default reference behavior is preserved. Configure it through Consul (not Vault); changes take effect after OrderService restarts. ItPaj configures the business ID for Sepidar code 200 (provider ID 2).
- When enabled, only a direct-SepidarDB quotation whose description contains the standalone Woo marker `GATEWAY:<non-empty-token>` receives a broker row. `BrokerPartyCode` resolves through `ACC.DL.Code` to exactly one active detailed account linked by `GNR.Party.DLRef` to a party with `GNR.Party.IsBroker = 1`. The service inserts `SLS.QuotationCommissionBroker` with that `PartyRef`, the new `QuotationRef`, and the configured `SalePortionPercent` in the same serializable transaction as the quotation.
- The public `IQuotationCommissionBrokerRegistrar.RegisterConfiguredBrokerAsync(quotationRef, cancellationToken)` service method owns this reusable write. `CreateAsync` invokes it automatically before committing the quotation; no separate HTTP call is required. If invoked outside quotation creation, it owns a serializable transaction and treats an identical existing assignment as an idempotent success.
- An enabled Woo broker write requires a non-empty broker code, a percentage in `(0, 100]` representable at two decimal places, and exactly one active matching broker party. Invalid configuration, missing mapping, or ambiguous mapping fails the transaction; it must not commit a quotation without its configured share. Disabled configuration, non-Woo descriptions, and non-SepidarDB providers preserve existing behavior.

## Data Contract Rule

- External contracts must not leak provider/internal identifiers.
- Swagger payload schema must match actual HTTP payload.

## Last Updated

- 2026-10-12
