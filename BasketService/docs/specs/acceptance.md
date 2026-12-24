[فارسی](./acceptance.fa.md)

# BasketService Acceptance Spec


## Positive Scenarios
- Core read scenarios return expected payload and status.
- Core write scenarios persist and return expected success status.
- Checkout from one device closes current basket and prevents duplicate checkout from stale state.

## Negative Scenarios
- Quantity over stock returns deterministic 400
- Invalid checkout prerequisites return 400/409
- If checkout validation reduces/removes items because stock changed, the corrected basket state is persisted and visible on the next refresh.
- If checkout fails because item quantity exceeds `MaxQuantity`, basket quantities are reduced/persisted on server and response returns `400 CheckoutValidationFailed` with `errors.adjustments[]` entries.
- Concurrent checkout from second device returns `409` with a deterministic conflict code.
- A basket left `Locked` for more than five minutes is atomically returned to `Active` on the next checkout or basket write; a newer lock remains protected as an in-progress checkout.
- If checkout fails before a payment start is confirmed, rollback uses its own bounded cancellation token so a disconnected/timed-out browser request cannot cancel the cleanup.
- Set-address, set-delivery, set-payment, clear, item update/remove, add, and guest-merge operations must not mutate a fresh `Locked` basket; they return `409 BasketMutationInProgress` without changing its lock timestamp.
- Parallel `SetPaymentMethod`/`SetDeliveryMethod` while checkout is holding the user lock must return deterministic `409` (`BasketMutationInProgress`) instead of unhandled `500`.
- If add/merge persistence is not durable (race/conflict), API must return deterministic `409` (`BasketPersistenceConflict` / `BasketMergePersistenceConflict`) instead of success.
- If checkout persistence hits a recoverable race/conflict (duplicate key / EF concurrency), API must return deterministic `409` (`BasketPersistenceConflict`) instead of unhandled `500`.
- Checkout dependency timeouts (Customer/Catalog) must fail fast within bounded timeout/retry policy and return controlled client-visible errors rather than hanging request chains.
- If CustomerService call fails with non-404 downstream error, checkout must return `customer_service_unavailable` instead of `CustomerProfileNotFound`.
- Login-followed-by-cart-sync and checkout must not trigger a forced customer refresh on every request; when a cached customer snapshot exists, basket address sync and checkout must complete without Sepidar refresh latency.
- Repeated `DELETE /v1/api/Me/Basket/Items/{itemId}` calls for the same item must be idempotent, and a successful delete must remain removed on immediate refresh.
- Basket reads repair placeholder-only product metadata so item names do not depend solely on delayed client hydration.
- If CatalogService becomes temporarily unavailable during checkout validation, checkout must not auto-remove or reduce basket lines and must return `503 CatalogValidationUnavailable` before an order or payment is created.
- If Catalog validation/pricing responds with only a subset of requested basket lines or contradictory duplicate rows for the same item, checkout must treat that snapshot as non-authoritative and must not persist stock-based deletions/reductions.

## Operational Scenarios
- Service starts with expected env and compose configuration.
- Health endpoint stays stable under normal load.

## Last Updated
- 2026-10-03
