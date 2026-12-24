[فارسی](./changelog.fa.md)

# CustomerService Runtime Migration Spec Changelog

## 1.0.26 (2026-10-31)
- **A customer created from a web-shop order now looks like one entered in Sepidar.** (1) The "(2)" name fields and the detailed-account English title hold the same text as the primary ones, not an English transliteration. (2) Names, detailed-account titles and the city are stored with Sepidar's Arabic letter forms (U+064A, U+0643), so the Sepidar search finds them; the name lookup uses the same forms. (3) The detailed-account title is first name then family name. (4) New optional `ServiceProvider:SepidarDb:CustomerDlCodeMin` / `CustomerDlCodeMax` (Consul `service-provider/sepidar-db/customer-dl-code-min` / `-max`): the next customer detailed-account code is the highest code inside that range plus one; unset keeps 50000..89999. (5) `CustomerCategoryForTax` is 2 (عادی) instead of 1 (Pos). (6) The phone is type 2 (mobile) instead of 1 (office). (7) `POST /v1/api/RealCustomer` accepts `address`, `city`, `province`, `postalCode` and stores a main address (type 3, "city - address", city looked up in `GNR.Location`, postal code digits); the national id is stored (the order service now sends it). Existing customers are not modified. Bumped CustomerService release version to `1.3.29`.

## 1.0.25 (2026-10-26)
- `GET /v1/api/Customer/Paged` no longer loads and joins every customer for each lookup. A new repository operation `GetCandidatesAsync` narrows the SQL query by national id, phone, first name and last name (a superset of the in-memory substring filters that still run afterwards, so results are identical); with none of those filters the previous full load is used. A new `exact=true` query parameter makes the national id and names compare for equality (a direct lookup) instead of containment; the Order service sends it. The Order service calls this endpoint for every order (national id lookup), and each call took 3-4 s and sometimes more than the caller's 30 s timeout, which made the order sync job fail on most runs.
- Added the `CustomerService.Application.Tests` project with a handler test. Bumped CustomerService release version to `1.3.28`.

## 1.0.24 (2026-10-19)
- Added the optional customer-specific `ServiceProvider:SepidarDb:DefaultCustomerGroupingRef` (Consul `service-provider/sepidar-db/default-customer-grouping-ref`, a `GNR.Grouping.GroupingID`). When a customer is created through the SepidarDB provider without a resolvable category, `GNR.Party.CustomerGroupingRef` is set to it. Unset keeps the previous behavior, so other customers are unchanged. Existing customers are not modified.
- Added the key to `appsettings.example.json`.
- Bumped CustomerService runtime/application version to `1.3.27`. Local build is not possible on the authoring workstation (Nexus restore returns 401); build and tests run in the pipeline.

## 1.0.23 (2026-09-18)
- Fixed the real root cause of the multi-minute delay (up to ~3 minutes, reported live against production for phone `09153366035`) before the profile page shows the customer's name/balance: `SepidarCustomerRepository.GetByPhoneAsync`'s `forceRefresh` path unconditionally called `SepidarDataCache.RefreshCustomersAsync()` -- a full, unbounded re-pull of Sepidar's *entire* customer list -- before even looking up the requested customer. Since `Me/Customer` defaults to `fresh=true` (1.0.22), every single profile-page load triggered this full, unbounded list refresh, blowing past any frontend/gateway request timeout on a tenant with a large customer list. This bypassed the bounded, targeted single-customer hydration (`TryHydrateWithBudgetAsync`, 4s budget) added in 1.0.22 for the exact same reason.
- Removed the eager full-list refresh from the `forceRefresh` path. Fresh balance for the requested customer is now obtained exclusively through the already-bounded, targeted `TryHydrateWithBudgetAsync` call; the customer list itself still self-refreshes on its own TTL via the existing snapshot cache, unaffected by this change.
- Bumped CustomerService runtime/application version to `1.3.26`.

## 1.0.8 (2026-06-19)

## 1.0.22 (2026-09-18)
- `GET /v1/api/Me/Customer` (the authenticated user's own profile read) now defaults `fresh=true` instead of `fresh=false`. The prior 1.0.21 fix correctly stopped the generic `ByPhone` contract (used by Basket checkout / InvoiceService customer resolution) from hydrating balance by default, but the real production frontend calls `Me/Customer` without an explicit `fresh` query param, so it silently lost balance display entirely. `Me/Customer` is a distinct endpoint from the `ByPhone` cache-backed contract and is not on that hot synchronous path, so it can afford the hydration attempt.
- Bounded the live Sepidar single-customer hydration call (in `SepidarCustomerRepository`, used by both `GetByPhoneAsync` with `forceRefresh=true` and `GetByIdAsync`) to a fixed 4-second budget via a linked `CancellationTokenSource`. Previously this call had no independent timeout and could take 8+ seconds (observed directly against production), which is a plausible trigger for frontend-side request timeouts being misread as a logged-out session. On timeout it now falls back to cached data instead of blocking further.
- Bumped CustomerService runtime/application version to `1.3.25`.

## 1.0.21 (2026-09-18)
- Fixed `SepidarCustomerRepository.GetByPhoneAsync`: it fetched full Sepidar customer data (balance/`AccountingRemainder`) synchronously on *every* call whenever the cached record had no balance, ignoring the `forceRefresh`/`fresh` flag entirely — in violation of the documented contract that the default `fresh=false` path must stay cache-backed for synchronous consumers (Basket checkout, InvoiceService customer resolution). This amplified request volume against Sepidar's single-customer endpoint and caused timeouts that cascaded into empty invoice lists (InvoiceService's resolver timed out and treated the customer as not found) and empty account balances (the failing hydration call was silently swallowed, returning stale cached data).
- Live hydration is now gated strictly on `forceRefresh` (`fresh=true`), matching the contract; the default path always returns cached data without blocking.
- Bumped CustomerService runtime/application version to `1.3.24`.

## 1.0.20 (2026-07-30)
- Restored the general Sepidar timeout to 30 seconds so a cold customer snapshot can be populated instead of every full-list request failing after two seconds.
- Bumped CustomerService runtime/application version to `1.3.21`.

## 1.0.19 (2026-07-30)
- Applied the Consul-backed `Sepidar:TimeoutSeconds` setting to the authenticated Sepidar HTTP client so `fresh=true` profile reads fall back to the cached customer within the caller timeout.
- Bumped CustomerService runtime/application version to `1.3.20`.

## 1.0.18 (2026-07-30)
- Real-customer signup, create, and update contracts now accept Persian letters and spaces only for first and last names.
- Bumped CustomerService runtime/application version to `1.3.19`.

## 1.0.17 (2026-07-07)
- Signup now creates a new Sepidar real-customer profile with its primary address in the initial customer create request, avoiding a partial customer-without-address state.
- Signup responses now include the completed customer address so the profile UI can render the primary address immediately after registration.
- `fresh=true` phone lookups now refresh the Sepidar customer list on cache miss before returning not found, covering newly-created profiles after cache lag.
- Bumped CustomerService runtime/application version to `1.3.17`.

- Added `phoneNumber` to the real-customer create contract so OrderService identity data is persisted and subsequent phone lookups resolve the same Sepidar customer.
- Made real-customer creation idempotent across exact national ID, phone, email, or first-name/last-name matches; an existing customer is returned instead of attempting a duplicate `ACC.DL` insert.
- Preserved Sepidar ID allocation exclusively through `FMK.spGetNextId`.
- Bumped service runtime version from `1.3.5` to `1.3.6`.

## 1.0.7 (2026-05-29)

- Fixed Sepidar DB customer creation to avoid referencing quantity credit columns missing in older schemas, so DB-mode inserts succeed.
- Bumped service runtime version from `1.3.3` to `1.3.4` (`CustomerService.Api.csproj` and `CustomerService.Api/.env`).

## 1.0.6 (2026-05-29)

- Allowed `POST /v1/api/RealCustomer` for M2M tokens with `customer.write` scope (CustomerWriteAccess) to support downstream order flows.
- Bumped service runtime version from `1.3.2` to `1.3.3` (`CustomerService.Api.csproj` and `CustomerService.Api/.env`).

## 1.0.5 (2026-05-09)

- Completed previously incomplete category command handlers in `CustomerService.Application` (`CreateCategory`, `UpdateCategory`, `DeleteCategory`) by wiring them to `ICustomerCategoryRepository`.
- Updated service README contract notes for provider-dependent category write behavior (`Database` supports writes; `Rest` keeps provider-level unsupported response).
- Bumped service runtime version from `1.3.1` to `1.3.2` (`CustomerService.Api.csproj` and `CustomerService.Api/.env`).

## 1.0.4 (2026-04-14)

- Collected runtime evidence over SSH from the production host using localhost/runtime-network access:
  - `GET http://localhost:5265/health` returned `200`.
  - `GET http://localhost:5265/` returned `200` and runtime version `1.3.0`.
  - Consul KV read for `nikplus/online-shop/prd/customer-service` returned `200` (42 keys observed).
  - Vault KV v2 read for `kv/data/nikplus/online-shop/prd/customer-service` returned `200`.
  - Consul discovery query `v1/health/service/customer-service?passing=true` returned `200` with one passing registration.
  - Canonical identifiers were verified:
    - `ServiceID=nikplus-prd-online-shop-customer-service-5265`
    - `CheckID=service:nikplus-prd-online-shop-customer-service-5265`
- Recorded remaining operational gap:
  - Consul `Check.Name` is currently `Service 'customer-service' check` and should be normalized to `customer-service-health` per checklist contract.

## 1.0.3 (2026-04-14)

- Added service-specific runtime migration checklist docs:
  - `CustomerService/docs/RUNTIME_MIGRATION_CHECKLIST.md`
  - `CustomerService/docs/RUNTIME_MIGRATION_CHECKLIST.fa.md`
- Updated overview current-state statements to match the implemented bootstrap order and current `.env` shape.
- Marked operational evidence steps as blocked until real runtime Consul/Vault/discovery access is available.

## 1.0.2 (2026-04-14)

- Verified real runtime provider readability on server for `nikplus/online-shop/prd/customer-service`:
  - Consul KV read succeeded with runtime token.
  - Vault secret read returned `200`.
- Registered canonical CustomerService discovery entry in Consul and verified passing health:
  - `ServiceID=nikplus-prd-online-shop-customer-service-5265`
  - `CheckID=service:nikplus-prd-online-shop-customer-service-5265`

## 1.0.0 (2026-04-10)

- Migrated spec set to runtime-migration structure (overview/contracts/acceptance) for centralized runtime governance.
- Added explicit Consul/Vault/bootstrap/discovery contracts aligned with `docs/RUNTIME_MIGRATION_CHECKLIST.md`.
- Added CI contract details for shared provider variables and per-service suffix derivation.
- Added fallback observability and rollout validation gates.

## 0.3.1 (2026-04-11)

- Unified authorization scope format to dot-separated names only.
- Scope claim parsing supports both a single space-separated `scope` claim and multiple `scope` claims.

## 0.3.0 (2026-02-17)

- Replaced generic baseline with service-logic aware spec content.
- Added explicit responsibility/dependency/negative-scenario contract notes.

## 0.2.0 (2026-02-17)

- Completed service-level baseline specs (`overview`, `contracts`, `acceptance`).

## 0.1.0

- Initial service-level spec baseline.
