[فارسی](./overview.fa.md)

# OrderService Overview Spec

## Scope

- Service: `OrderService`
- Default port: `5271`
- API prefix: `v1/api`

## Responsibilities

- Order creation and tracking
- Quotation/order integration with Sepidar
- Order lifecycle state transitions
- Resolve or create customers via CustomerService when order creation omits `CustomerId`
- Strictly resolve an explicitly supplied upstream `ProductCode` before customer creation or quotation persistence; preserve legacy `ItemId` behavior when it is omitted.
- Preserve the final Woo quotation description and structured payment markers from the canonical `description` request field, while accepting legacy `notes` payloads for compatibility.
- For Woo-origin direct-SepidarDB quotations, optionally persist the customer-configured intermediary and sale-share row atomically with the quotation.
- In `SepidarRest` mode, startup/runtime must not depend on SQL-backed optional persistence.

## Key Dependencies

- BasketService
- CustomerService
- SepidarGateway
- Centralized runtime providers via `AddConfigLoaderExtension(...)` (`Consul` + `Vault`) before config-dependent registrations
- `GET /v1/api/Customer/ByPhone/{phone}` is the canonical cache-backed lookup for `Me/Orders` and phone-based order creation flows.

## Architecture Rule

- Keep handler-centric CQRS and Vertical Slice boundaries.
- Keep Domain/Application/Infrastructure separation clean.

## Last Updated

- 2026-10-16
