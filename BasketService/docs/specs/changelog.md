[فارسی](./changelog.fa.md)

# BasketService Spec Changelog

## 0.5.25 (2026-10-03)
- Recover `Locked` baskets atomically after a five-minute checkout lease expires, and prevent basket writes from extending or bypassing a fresh checkout lock.
- Run failed-checkout rollback with its own bounded token so caller cancellation cannot strand the basket in `Locked`.
- Bumped Basket runtime service version metadata to `1.1.68`.

## 0.5.24 (2026-07-30)
- Fixed checkout-adjustment deletion for entities already marked `Deleted` by EF relationship fixup; removed products no longer revive as zero-quantity rows with an empty item id.
- Bumped Basket runtime service version metadata to `1.1.65`.

## 0.5.23 (2026-07-30)
- Fixed tracked basket-item deletion so checkout corrections and clear-basket operations remove rows instead of persisting zero-quantity/empty-item tombstones.
- Low-stock threshold failures now report that the product is not currently sellable instead of claiming that a requested quantity of one exceeds a physical quantity of three.
- Bumped Basket runtime service version metadata to `1.1.64`.

## 0.5.22 (2026-07-30)
- Catalog checkout validation now uses a 30-second timeout with three retries and a 500ms backoff to tolerate transient Sepidar/catalog latency.
- If payment initialization fails before a gateway transaction starts, the basket returns to Active; retrying reuses the OrderService quotation by basket id instead of leaving the user stuck in Locked.
- Bumped Basket runtime service version metadata to `1.1.63`.

## 0.5.21 (2026-07-22)

- Checkout inventory correction messages now use Persian, human-readable text with the product snapshot title and requested/available quantities.
- Bumped Basket runtime service version metadata to `1.1.62`.

## 0.5.20 (2026-07-21)
- Checkout now submits sale type/unit to Catalog's existing authoritative checkout-validation endpoint and uses its live price, tax, currency, quantity, and stock result directly; it no longer replaces the checkout price with a cached price-resolution result.
- The existing `CheckoutValidationFailed` response remains the NikPlus UI contract for basket corrections through `errors.adjustments[]`; no order or payment is created until the user reviews the corrected basket and retries.
- Bumped Basket runtime service version metadata to `1.1.61`.

## 0.5.19 (2026-07-21)
- Changed checkout inventory validation to fail closed: when CatalogService cannot provide an authoritative validation response, `503 CatalogValidationUnavailable` is returned before any order or payment is created.
- Preserved the basket unchanged during that transient outage; the user can retry after the catalog becomes available.
- Bumped Basket runtime service version metadata to `1.1.60`.

## 0.5.18 (2026-07-06)
- Versioned the resolved-price cache key to invalidate stale checkout prices after the catalog pricing policy changed to use the highest Sepidar price-note fee.
- Bumped Basket runtime service version metadata to `1.1.59`.

## 0.5.17 (2026-07-04)
- Checkout now persists basket totals from the final validated item snapshot before the basket is locked and checked out, preventing stale zero totals on checked-out baskets while the order/payment amount is correct.
- Bumped Basket runtime service version metadata to `1.1.58`.

## 0.5.16 (2026-04-28)
- Checkout no longer hard-fails with `CatalogValidationUnavailable` when only the checkout-validate call is temporarily unavailable; it now continues with the current basket snapshot and lets downstream order creation use stock fallback.
- Partial or contradictory checkout-validation snapshots remain non-authoritative and must not trigger stock-based cart reductions.
- Bumped Basket runtime service version metadata to `1.1.53`.

## 0.5.15 (2026-04-28)
- Treat checkout validation/pricing responses as transient catalog outages when they return only a subset of requested basket lines or contradictory duplicate rows for the same item.
- Prevented client-side background cart sync from wiping recent local cart changes after deterministic `4xx` basket sync failures; the cart now preserves the local snapshot and stops destructive auto-refresh in that state.
- Bumped Basket runtime service version metadata to `1.1.52`.

## 0.5.14 (2026-04-26)
- Separated transient Catalog checkout/pricing outages from authoritative inventory mismatches.
- Basket checkout no longer auto-removes cart lines when Catalog validation returns timeout/invalid-response/unreachable failures.
- Added deterministic gateway-facing checkout codes `CatalogValidationUnavailable` and `CatalogPricingUnavailable`.
- Bumped Basket runtime service version metadata to `1.1.51`.

## 0.5.13 (2026-04-22)
- Removed forced `fresh=true` customer lookups from Basket checkout/address synchronization hot paths so cart sync and checkout use the cache-backed Customer snapshot instead of triggering a Sepidar refresh.
- Prevented `customer_service_unavailable` timeouts during login-followed-by-checkout flows when Sepidar/customer refresh latency is high.
- Bumped Basket runtime service version metadata to `1.1.50`.

## 0.5.12 (2026-04-18)
- Removed legacy env overrides for basket limits (`BASKET_LIMITS_MAX_ITEMS`, `BASKET_LIMITS_MAX_TOTAL_PRICE`) from Basket startup and local `.env`.
- Clarified the canonical runtime contract: `BasketLimits` is non-sensitive config and belongs in `appsettings.json` defaults plus Consul app-config, not `.env` or Vault.

## 0.5.11 (2026-04-18)
- Completed BasketService runtime migration alignment to shared discovery/config contracts:
  - replaced local discovery resolver helper with shared `ResolveBaseUrlOrThrow` from `ServiceDiscoveryExtension`,
  - removed direct internal dependency `BaseUrl` defaults from `appsettings.json` and moved to `ServiceDiscovery:Services` consumer config,
  - kept `*_BASE_URL` values as compatibility fallback in env only,
  - added missing `ServiceDiscoveryExtension` project references for Basket API/Infrastructure,
  - bumped runtime service version metadata to `1.1.49`.

## 0.5.10 (2026-04-12)
- Migrated API startup bootstrap to `ConfigLoaderExtension` so centralized Consul/Vault values are merged before option binding and runtime registrations.
- Kept discovery-first dependency resolution contract in infrastructure; environment base URLs remain fallback-only for provider outage scenarios.

## 0.5.9 (2026-04-11)
- Unified checkout quantity-correction contract: `MaxQuantity` overages now follow the same `CheckoutValidationFailed` path used for stock validation.
- Checkout now persists server-authoritative quantity reductions for `MaxQuantity` overages before returning error.
- `CheckoutValidationFailed` now carries structured adjustment lines in `errors.adjustments[]` (`Item {itemId}: requested {qty}, available {qty}`) for deterministic client auto-correction.

## 0.5.8 (2026-03-30)
- Refactored basket item deletion persistence to direct row-delete semantics (`ExecuteDelete` + basket timestamp update) to avoid aggregate update re-insert side effects.
- Delete flow remains idempotent and now re-reads server state after persistence to return a synchronized basket snapshot.

## 0.5.7 (2026-03-30)
- Hardened `Checkout` and basket item deletion persistence paths so recoverable duplicate-key / EF concurrency conflicts now return deterministic `409 BasketPersistenceConflict` instead of unhandled `500`.
- Added bounded timeout + limited retry policy for checkout-time `CustomerService` and `CatalogService` calls to prevent long-running request chains.
- Updated checkout acceptance/contracts to require fail-fast dependency behavior and deterministic conflict signaling.

## 0.5.6 (2026-03-29)
- Checkout validation is now server-self-healing: when stock validation fails, the basket persists server-authoritative item removals/reductions before returning `CheckoutValidationFailed`.
- Basket reads now repair incomplete item snapshots (`TitleSnapshot` / `ProductSnapshot`) from catalog data so cart item names are available immediately after refresh.
- Invalid basket rows with empty item ids or non-positive quantity are cleaned during normal basket reads/writes.

## 0.5.5 (2026-02-22)
- Hardened per-user mutation lock timeout handling in `MeController.RunLockedMutationAsync`: lock wait cancellation now returns deterministic `409` (`BasketMutationInProgress`) instead of surfacing unhandled `OperationCanceledException` as `500`.
- Reduced false payment-method failure during long checkout windows by failing fast on lock contention (client can refresh/retry with explicit conflict code).
- Reduced duplicate customer-id lookups inside checkout handler by reusing already resolved `CustomerId`, improving checkout latency under slow downstream customer calls.

## 0.5.4 (2026-02-22)
- Fixed cart mutation race between `GET /v1/api/Me/Basket` and write endpoints by serializing `GetBasket` under the same per-user lock used for mutations.
- Fixed false `DbUpdateConcurrencyException` path where new basket items could be tracked as updates; repository now enforces `Added` state for non-existing rows during aggregate update.
- Checkout flow is now stable after add/update under concurrent refresh and no longer fails with false `EmptyBasket` when item persistence succeeds.

## 0.5.3 (2026-02-22)
- Fixed false-success race in `AddItem`: after recoverable persistence conflict, handler now verifies durable state from repository before returning success.
- Hardened `MergeGuestBasket` to avoid returning success on non-durable writes; added deterministic conflict signaling (`BasketMergePersistenceConflict`) when merge persistence cannot be confirmed.

## 0.5.2 (2026-02-22)
- Fixed merge regression for new guest items without `SaleTypeId`: base price metadata is now resolved again for this path.
- Prevented false-empty server basket after merge in checkout flow by restoring required product lookup only for missing-sale-type new rows.

## 0.5.1 (2026-02-22)
- Fixed `POST /v1/api/Me/Basket/Merge` null-request handling to prevent unhandled `500` when guest item payload is missing/empty.
- Preserved merge endpoint behavior by defaulting missing `GuestBasketItems` to an empty list.

## 0.4.0 (2026-02-19)
- Added explicit multi-device checkout conflict contract (`CheckoutInProgress`, `BasketAlreadyCheckedOut`, `BasketStateConflict`).
- Documented server-authoritative basket consistency and client auto-refresh requirement after 409 conflicts.

## 0.5.0 (2026-02-22)
- Hardened guest merge path to avoid unhandled timeout/cancellation failures under heavy carts.
- Documented best-effort merge behavior so cart snapshot remains recoverable instead of surfacing generic 500.

## 0.3.0 (2026-02-17)
- Replaced generic baseline with service-logic aware spec content.
- Added explicit responsibility/dependency/negative-scenario contract notes.

## 0.2.0 (2026-02-17)
- Completed service-level baseline specs (`overview`, `contracts`, `acceptance`).

## 0.1.0
- Initial service-level spec baseline.
