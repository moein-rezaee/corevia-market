[فارسی](./contracts.fa.md)

# BasketService Contracts Spec


## API Base
- `http://<host>:5269/v1/api`

## Core Contract Areas
- Add/set/remove item
- Merge guest basket
- Checkout command and validation contract
- Read-time basket metadata repair for incomplete item snapshots

## Status And Error Contract
- Validation/business input errors: 400
- Unauthorized/forbidden: 401/403
- Not found: 404
- Business conflict: 409
- Not implemented (explicit): 501
- Basket persistence failures in add/merge flows must return deterministic `409` conflict codes (no false-success response).
- Checkout persistence failures caused by recoverable races/conflicts (including duplicate-key and EF concurrency conflicts) must return deterministic `409 BasketPersistenceConflict` instead of unhandled `500`.
- Item deletion persistence must be idempotent and deterministic: `DELETE /v1/api/Me/Basket/Items/{itemId}` must not perform aggregate re-insert side effects and should persist via direct row removal semantics.
- When checkout validation fails because inventory changed, BasketService must persist the server-authoritative item reductions/removals before returning `400 CheckoutValidationFailed`.
- When basket item quantity exceeds `MaxQuantity`, BasketService must persist server-authoritative reductions before returning `400 CheckoutValidationFailed`.
- `CheckoutValidationFailed` responses must include structured adjustment lines in `errors.adjustments[]` using format: `Item {itemId}: requested {qty}, available {qty}`.
- Invalid basket rows (`Guid.Empty` item ids or zero/non-positive quantities) must not survive the next successful basket read/write cycle.
- If basket item metadata is incomplete (`TitleSnapshot`/`ProductSnapshot` missing or placeholder-only), `GET /v1/api/Me/Basket` must repair snapshots from catalog data before returning the basket.
- Customer/Catalog dependency calls used during checkout must run with bounded request timeouts and limited retries so checkout does not hang indefinitely.
- If customer lookup fails because CustomerService is unavailable or returns non-404 downstream failure, checkout must return a controlled gateway error with code `customer_service_unavailable` (and must not map it to `CustomerProfileNotFound`).
- Basket hot-path customer lookups used for checkout and address synchronization must use the cache-backed `GET /Customer/ByPhone/{phone}` contract and must not force an upstream refresh on each request.
- Catalog checkout validation must distinguish between authoritative inventory mismatch and transient catalog unavailability:
  - authoritative stock/quantity mismatch may still persist server-side reductions and return `400 CheckoutValidationFailed`,
  - transient catalog timeout/invalid-response/unreachable states must not remove basket lines and must not auto-apply stock reductions from an incomplete upstream snapshot.
- If checkout validation is temporarily unavailable, BasketService must fail closed with `503 CatalogValidationUnavailable` before creating an order or starting a payment. A cached basket is only a browsing snapshot and must not be used to sell unverified stock.
- If checkout validation/pricing returns a partial or internally inconsistent catalog snapshot for the requested basket lines, BasketService must treat that response as non-authoritative and must not remove/reduce basket lines based on that snapshot.
- Checkout must persist `TotalPrice`, `TaxAmount`, and `DiscountAmount` from the final validated basket items before locking/checking out the basket so stored basket totals match the order and payment amount.

## Conflict Codes (Checkout)
- `CheckoutInProgress` (`409`): another device is finalizing this basket right now.
- `BasketAlreadyCheckedOut` (`409`): this basket already completed on another device.
- `BasketStateConflict` (`409`): basket state changed outside current request scope.
- `BasketMutationInProgress` (`409`): another basket mutation is still in progress (for example while checkout is holding the per-user lock); client must refresh and retry.
- A checkout lock older than five minutes is considered abandoned and may be atomically recovered to `Active` by the next checkout or basket write. Locks younger than five minutes remain protected; write attempts against them return `409 BasketMutationInProgress` without refreshing `UpdatedAt`.
- Failure cleanup after a checkout request is cancelled uses a separate five-second bounded token and is not cancelled with the caller's request.

## Conflict Codes (Mutation Persistence)
- `BasketPersistenceConflict` (`409`): add/update/remove mutation could not be durably persisted; client must refresh and retry.
- `BasketMergePersistenceConflict` (`409`): guest merge could not be durably persisted; client must refresh and retry.

## Client Contract
- On these conflict codes, clients must auto-refresh basket from server and show user-friendly guidance.
- Clients must not keep stale local cart state as source of truth after conflict.

## Data Contract Rule
- External contracts must not leak provider/internal identifiers.
- Swagger payload schema must match actual HTTP payload.

## Last Updated
- 2026-10-03
