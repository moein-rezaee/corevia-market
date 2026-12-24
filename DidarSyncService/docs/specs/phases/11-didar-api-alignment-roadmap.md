[فارسی](./11-didar-api-alignment-roadmap.fa.md) | [English](./11-didar-api-alignment-roadmap.md)

# Didar API Alignment Correction Roadmap

This roadmap was written after reviewing the current implementation against public Didar documentation and the Didar/Sepidar connection guide. The goal is to correct external contracts without changing core boundaries.

## Sources Reviewed

- `https://didar.me/api-help/`
- `https://support.didar.me/docs/اتصال-دیدار-به-نرم-افزار-حسابداری-سپید/`
- Product and deal Postman Documenters linked from Didar API Help.

## Review Result

The internal service logic for snapshot, history, retry, outbox, and idempotency is defensible, but the Didar adapter was not aligned with the real Didar API shape. This service must be a full independent equivalent of Sepidar/Didar sync, not a supplement to the official integration. Didar docs show API key auth through query string `apikey`, responses generally under `Response`, search output with `Response.TotalCount` and `Response.List`, and paging through `From` and `Limit`. The previous implementation had generic REST assumptions such as `Authorization` header, `v1/api/products` paths, and `page/pageSize/statuses` queries.

## Confirmed Gaps

### Gap 01 - Didar API Authentication Shape

Severity: Critical

Current:

- `DidarApi:ApiKeyHeaderName` defaulted to `Authorization`.
- `DidarProductGateway` and `DidarOrderSource` sent API key as header/Bearer.

Expected:

- Didar API key must be added to query string with name `apikey`.
- Auth must be uniform and testable for every Didar request, including search/create/update.

### Gap 02 - Didar Search Envelope And Paging

Severity: Critical

Current:

- Order source used GET with `page` and `pageSize`.
- Parser only recognized `data/items/orders` and did not read `Response.List`.
- Paging stopped by `fetchedOrders.Count < pageSize`.

Expected:

- Search uses payload `From`, `Limit`, and `Criteria`.
- Search response is read from `Response.List`.
- Paging completion uses `Response.TotalCount` plus `From + count`.

### Gap 03 - Product Gateway Endpoints And Payload

Severity: High

Current:

- Default product paths were assumed: `v1/api/products/by-code/{code}`, `v1/api/products`, and `v1/api/products/{id}`.
- Create/update payload used generic camelCase fields.

Expected:

- Product endpoints must be confirmed from the official Didar Postman collection.
- Payload must use real Didar product fields, not an assumed contract.
- Lookup must use official product search with code/SKU criteria.

### Gap 04 - Order Source Semantics

Severity: High

Current:

- Orders were assumed to be an `orders` endpoint.
- `Won`, `Paid`, and `ReadyToSync` were assumed order statuses.

Expected:

- Didar sales concepts are generally `Deal`/transaction-oriented; invoice/pre-invoice data may live inside a deal.
- The service must determine whether order sync input comes from `Deal`, invoice/pre-invoice, extra fields, or pipeline stage.
- Allowed statuses must map to real Didar values such as deal stage/status or a custom marker, not assumed order statuses.

### Gap 05 - Sepidar Direction And Responsibility

Severity: Medium

Current:

- This service directly dispatches Didar orders to an internal Sepidar gateway/adapter.

Expected:

- Architecture decision is final: this service fully replaces the official Didar-Sepidar integration for the configured data scope.
- Sepidar dispatcher must complete idempotent Sepidar order/invoice creation.
- Official Didar-Sepidar integration must not have a parallel write path for the same tenant/company and same orders.
- Internal duplicate prevention uses successful history, unique constraints, and idempotent payload; external duplicates can only be controlled by disabling the parallel write path.

## Correction Phase 11 - Didar API Contract Alignment

Status: Implemented and Unit-Verified - 2026-05-31; live deal sample and final order field mapping still pending

### Goal

Align the Didar adapter with the real Didar API contract and remove assumed endpoint/auth/paging behavior.

### Implemented Deliverables

- `DidarApiOptions` with real contract fields: base URL, API key, `ApiKeyQueryName=apikey`, product search/save/update, deal search/get, and search field names `From`, `Limit`, `Criteria`.
- Shared `DidarApiRequestBuilder` for adding `apikey` to query string and building JSON requests.
- Shared `DidarApiEnvelopeParser` for reading `Response`, `Response.List`, and `Response.TotalCount`.
- Product lookup changed to official search with code/SKU criteria.
- Product create/update moved to configurable Didar product save/update endpoints; current payload is compatibility-conservative until sandbox confirms all official fields.
- Order source moved from assumed `orders` endpoint to configurable `DealSearchEndpoint`/`DealGetEndpoint` with `From`/`Limit` and `Response.List`.
- Unit tests cover product gateway lookup/create/update request shape, `From`/`Limit`/`Criteria`, query-string `apikey`, `Response.List`, and conservative save/update payload.
- Unit tests cover `FetchOrdersByIdsAsync`, `deal-get`, distinct ids, `404` skip, status filter, query-string `apikey`, and no cursor advancement.
- `appsettings.json` updated with real endpoints and assumed defaults removed.
- Phase 12 smoke tooling added for preflight/live verification.

### Not Done Yet

- Full order/deal mapping tests must be completed after sandbox samples are final.
- Exact Didar product payload and required field names must be finalized with real sandbox request/response.
- Exact deal/order, customer, address, line item, status/stage/marker, and amount mapping must be finalized from sandbox samples.
- It is still unclear whether final order filtering should use `Status`, pipeline stage, a custom field, or another marker; `AllowedOrderStatuses` is empty and requires environment-specific configuration.
- Live populated deal sample is still missing.

### Spec Update

- `contracts.md`: Didar API auth, envelope, paging, product/deal mapping.
- `overview.md`: service role as full replacement for the official Didar-Sepidar integration.
- `acceptance.md`: smoke scenarios for Didar product search/save and deal/order fetch.
- `changelog.md`: alignment status and remaining verification work.

### Done

- No Didar request is sent without query-string `apikey`.
- No Didar parser is limited to assumed `data/items` envelope; it reads `Response.List`.
- Didar paging uses `From/Limit` and `TotalCount`.
- Product lookup/create/update runs through configurable Didar endpoints.
- Didar order/deal source reads from configurable deal path.
- The service creates Sepidar order/invoice itself, and official Didar-Sepidar integration is not active for the same write path.
- Internal order sync rerun does not duplicate Sepidar order/invoice.

### Completion Criteria Still Open

- Record at least one successful read-only smoke for product search and deal search with a real API key.
- If the environment allows it, run and sanitize controlled product save/update smoke on a test product.
- Use sanitized samples in `docs/specs/integration-samples/` as the basis for mapping updates in `contracts.md`.
- Minimum unit tests for Didar helpers, parser/paging, `deal-get`, and product gateway exist and `DidarSyncService.Infrastructure.Didar.Tests` passes 11 tests.

### Implementation Notes

- Didar auth moved to shared `DidarApiRequestBuilder`, which adds `apikey` to every Didar request query string.
- Shared `DidarApiEnvelopeParser` handles `Response`, `Response.List`, and `Response.TotalCount`.
- Product lookup uses search with `From`/`Limit`/`Criteria`; product save/update uses new configurable endpoints.
- `DidarProductGateway` tests cover product search, missing id lookup, create product, and update product with fake `HttpClient`.
- `DidarOrderSource` tests cover fetch by id with fake `HttpClient`, preserving manual/retry behavior without cursor advancement and without dispatching disallowed statuses.
- Order source moved from assumed `orders` to `DealSearchEndpoint` and `From`/`Limit` paging; final deal/order mapping must be stabilized by Phase 12 sandbox samples.
- Local build of `DidarSyncService.Api` and `Corevia.sln` succeeded; existing solution warnings are outside this phase.
- Local `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` succeeded on 2026-05-31: 11 passed, 0 failed, 0 skipped.

## Correction Phase 12 - Live Sandbox Verification

Status: Product Write Live Smoke Executed - 2026-05-30; deal-get sample and order field mapping still pending

### Goal

Validate the corrected contract with a real account/sandbox and record smoke outputs.

### Deliverables

- Read API key from Didar panel and keep it only in secret/env, not in repo.
- Run read-only smoke for product search and deal search.
- Run controlled create/update product smoke only when the environment allows it.
- Run read-only smoke for a test deal/invoice.
- Document sanitized response samples in `docs/specs/integration-samples/`.

### Spec Update

- `contracts.md`: sanitized response samples and final mapping.
- `acceptance.md`: smoke criteria.
- `changelog.md`: verification result.

### Completion Criteria

- Read-only Didar smoke with a real API key succeeds for product search and deal search.
- Write endpoints run only on test data and with environment approval.
- Product write smoke succeeds with a valid `ProductCategoryId`.
- Payload/response samples are stored without secrets.

### Current State

- Read-only `product-search` and `deal-search` ran with a real API key and returned HTTP 200.
- `product-categories` ran with a real API key and returned a valid production category.
- `product-save` ran with official `Product` wrapper, valid `ProductCategoryId`, and test code `COREVIA-SMOKE-*`; it returned HTTP 200.
- Product search after write returned the created product in array `Response`.
- `product-search.*.sanitized.json`, `product-categories.response.sanitized.json`, `product-save.*.sanitized.json`, `deal-search.*.sanitized.json`, and `didar-smoke-summary.sanitized.json` are stored without secrets.
- Live deal sample returned `Response.TotalCount = 0` and `Response.List = []`; order/customer/address/line mapping is still not final.
- `deal-get` did not run because `DIDAR_SMOKE_DEAL_ID` was not configured.
- Phase 12 is complete for product endpoints and deal search, but Phase 10 is not rollout-ready before a populated deal sample and Sepidar verification.

### Implementation Notes

- Added independent `DidarSyncService.Tools.DidarSmoke` tool.
- Tool reads secrets only from env and does not store API key in repo or sanitized output.
- Read-only product search and deal search smoke are available.
- Deal get is optional through `DIDAR_SMOKE_DEAL_ID`.
- Product save runs only with `DIDAR_SMOKE_ENABLE_WRITE=true`.
- Sanitized outputs are written under `docs/specs/integration-samples/`.
- Preflight missing required env and HTTP/network errors produce sanitized summaries for auditability.
- Smoke tool build succeeded.
- Preflight runner stopped with exit code `2` when `DIDAR_API_BASE_URL` and `DIDAR_API_KEY` were absent.
- Sanitized preflight summary was stored in `docs/specs/integration-samples/didar-smoke-summary.sanitized.json`.
- Live read-only execution happened on 2026-05-30 with env-provided credentials.
- Local .NET runner failed before request with `System.Net.CookieContainer`; read-only verification was completed through curl with a temporary config file, and credential-bearing temporary files were removed.
- Live product write ran on 2026-05-30 through `api/product/categories` and `api/product/save`.
- Consul keys `didar-api/product-categories-endpoint` and `didar-api/default-product-category-id` were provisioned and read back.
