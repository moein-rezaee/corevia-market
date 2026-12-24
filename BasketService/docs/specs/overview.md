[فارسی](./overview.fa.md)

# BasketService Overview Spec


## Scope
- Service: `BasketService`
- Default port: `5269`
- API prefix: `v1/api`

## Responsibilities
- User basket state
- Set-quantity operations
- Checkout precondition validation
- Server-side auto-adjust of invalid basket quantities during checkout validation
- Snapshot self-healing for basket item metadata (`TitleSnapshot` / `ProductSnapshot`) on read
- Multi-device consistency for the same authenticated user basket
- Deterministic conflict signaling when basket state changes outside the current device

## Key Dependencies
- CatalogService
- CustomerService
- OrderService
- PaymentService

## Architecture Rule
- Keep handler-centric CQRS and Vertical Slice boundaries.
- Keep Domain/Application/Infrastructure separation clean.
- Server is the source of truth for cart/checkout state.
- The live CatalogService validation is the authority immediately before checkout. If it is unavailable, checkout fails closed and no order/payment is created from a stale basket snapshot.

## Multi-Device Behavior
- One active basket per user is the source of truth.
- If checkout is already in progress on another device, service returns `409` + `CheckoutInProgress`.
- If basket was already checked out on another device, service returns `409` + `BasketAlreadyCheckedOut`.
- If basket state is stale/changed externally, service returns `409` + `BasketStateConflict`.
- Clients should re-fetch the basket snapshot after these conflicts instead of asking users for manual refresh.

## Last Updated
- 2026-07-21
