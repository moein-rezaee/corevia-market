[فارسی](./acceptance.fa.md)

# OrderService Acceptance Spec

Woo financial-flow acceptance (pending): a rolled-back quotation emits no `OrderCreated`/financial event; a committed quotation is visible before publication; concurrent/retried requests and publisher restart yield one persisted quotation and one durable logical event ID; retry sends that same ID, and a missed post-commit publication is recovered from persistent state. The existing generic best-effort publisher does not pass this gate.

## Positive Scenarios

- With `QuotationCommissionBroker:Enabled=true`, a Woo quotation description containing `GATEWAY:<token>`, and a unique active broker mapped from the configured `BrokerPartyCode`, OrderService commits one `SLS.QuotationCommissionBroker` row with the configured percentage and correct quotation/party references in the same transaction.
- With the feature disabled, or for a quotation without the Woo gateway marker, OrderService creates no commission-broker row and preserves existing behavior.
- Calling the public registrar method for an already identically assigned quotation is idempotent; the broker-row identifier is allocated by `FMK.spGetNextId` through `SepidarDbWriteCoordinator`.
- Core read scenarios return expected payload and status.
- Core write scenarios persist and return expected success status.
- Create order succeeds when `BasketId` is omitted, without idempotent dedup.
- Create order resolves/creates a customer when `CustomerId` is missing and billing info provides a phone or email.
- Create order with CustomerService lookup `404` or a successful empty lookup can create a customer when identity data is available.
- Create order still succeeds when `CustomerId` is missing, phone is empty, but email is provided (fallback first name applied if missing).
- Create order persists Sepidar quotation items without referencing absent schema-variant columns such as `IsReadyForProductOrder`.
- Create order succeeds for upstream sync payloads that send a product code/SKU when Catalog verification returns an active product with a Sepidar item business ID.
- A JSON `description` is persisted as the quotation description; legacy JSON `notes` is mapped there only when `description` is null/blank, and `description` wins if both are present.
- When upstream sends explicit `ProductCode`, Catalog verification succeeds before customer creation and the repository receives only its active Sepidar item business ID.
- When explicit `ProductCode` is blank, unknown, or inactive, order creation returns HTTP 400 and performs neither customer creation nor quotation persistence; Catalog outage or malformed mapping returns HTTP 502 and also performs no writes.
- When `ProductCode` is absent, existing callers retain legacy `ItemId` behavior.
- Create order succeeds for a multi-warehouse upstream sync payload with an empty order/item `StockId`, and the Sepidar quotation item omits `StockRef`.
- A sync-created Sepidar quotation stores a midnight date value, so a user can create another quotation manually on the same business date.
- A sync-created Sepidar quotation and its items show a non-empty net amount calculated from non-null price, discount, addition, tax, and duty components.

## Negative Scenarios

- An enabled Woo broker write with a missing broker code, invalid share percentage, no active matching broker party, or an ambiguous broker mapping rolls back both the commission-broker row and the quotation.
- Invalid state transition returns 409
- Unsupported upstream feature returns 501
- Create order with CustomerService lookup provider failure (`408`, `429`, `5xx`, timeout, network, auth/provider failure, or malformed response) fails without calling customer creation.
- Customer creation failure after a lookup miss fails order creation and remains retryable by upstream sync callers.

## Operational Scenarios

- Service starts with expected env and compose configuration.
- Service starts in `SepidarRest` mode even when SQL Server is absent/unreachable.
- Health endpoint stays stable under normal load.
- `GET /v1/api/Me/Orders` still returns the current user's orders when CustomerService `ByPhone` responds with the canonical direct customer DTO shape.
- `GET /v1/api/Me/Orders` remains compatible with the legacy paged-wrapper `ByPhone` payload during rollout.
- If Sepidar cache contains duplicate rows for one quotation, `GET /v1/api/Me/Orders` still reports the correct unique `TotalCount` and no numbered page repeats the same quotation from page 1.
- If basket-originated order creation omits per-line `StockId` because upstream checkout validation was transiently unavailable, OrderService still creates the order by resolving the default stock from Catalog defaults.
- In `SepidarRest`, order creation succeeds quickly with a local order id even when Sepidar quotation creation is slow.
- Immediately after async checkout order creation, `GET /v1/api/Me/Orders` includes the local proforma for the current customer even before the Sepidar quotation list snapshot refreshes.
- After background quotation sync succeeds, `GET /v1/api/Order/{id}` returns `providerOrderId` and `sepidarSyncStatus=Synced`.
- After background quotation sync succeeds, `GET /v1/api/Order/{providerOrderId}` returns the synced Sepidar quotation with items even if the quotation list cache has not refreshed yet.
- If Sepidar quotation creation fails after all retry attempts, `GET /v1/api/Order/{id}` returns `sepidarSyncStatus=Failed` with `sepidarSyncError` populated.

## Last Updated

- 2026-10-12
