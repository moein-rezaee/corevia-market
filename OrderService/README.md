[فارسی](./README.fa.md)

# Order Service

Order Service owns the market order intent and syncs Sepidar Quotations through SepidarGateway. In `SepidarRest` mode, checkout creates a cache-backed local order immediately and a background worker syncs the matching Sepidar quotation so slow Sepidar responses do not block Basket checkout.

## Configuration

- Non‑sensitive settings:
  - `OrderService/OrderService.Api/appsettings.json`
    - `Jwt`: token validation (Issuer/Audience)
    - `Swagger`: title/description/version
    - `HttpClientRest`: shared HTTP client settings for calling SepidarGateway (`TimeoutSeconds`, `RetryCount`, `RetryBaseDelayMilliseconds`).
    - `Order:SepidarSync`: async quotation sync controls (`Enabled`, `CacheTtlMinutes`, `MaxAttempts`, `RetryDelaySeconds`)
    - `Sepidar.Provider`: provider selection (`Rest` or `DB`)
    - `SepidarDb`: database connection settings (when using DB provider)
    - `ServiceProvider.DefaultProvider`: active infrastructure provider (`SepidarRest` or `SepidarDB`)
  - Customer-scoped Woo intermediary settings are loaded from Consul by `AddConfigLoaderExtension(...)`: `QuotationCommissionBroker:Enabled`, `BrokerPartyCode`, and `SalePortionPercent`. The default is disabled; these non-secret values do not belong in Vault, and edits apply after restarting OrderService.
- Environment variables:
  - `OrderService/OrderService.Api/.env`
    - `ASPNETCORE_ENVIRONMENT`
    - `ASPNETCORE_URLS`
    - `SEPIDAR_BASE_URL` (e.g. `http://sepidar-gateway:5090`)
    - `SERVICE_PROVIDER`: provider selection override (`SepidarRest` or `SepidarDB`)
    - `SEPIDAR_PROVIDER_NAME`: provider name for business ID generation (default: `sepidar`)
    - `SQLSERVER_HOST`, `SQLSERVER_PORT`, `SQLSERVER_DB`, `SQLSERVER_USER`, `SQLSERVER_PASSWORD`: SQL Server connection (when using DB provider)
    - `JWT_SECRET` (must match IdentityService)
    - `ORDER_APP_VERSION`

## Integration Events

Events are published via EventBus using camelCase JSON payloads and routing keys `event.orderservice.<eventname>`:

| Event                 | Routing Key                              | Fields                                                                                                   |
| --------------------- | ---------------------------------------- | -------------------------------------------------------------------------------------------------------- |
| `OrderCreated`        | `event.orderservice.ordercreated`        | `orderId, orderNumber, customerId, addressId, currencyId, saleTypeId, totalAmount, itemCount, orderDate` |
| `OrderClosed`         | `event.orderservice.orderclosed`         | `orderId, orderNumber, customerId, totalAmount`                                                          |
| `OrderDeleted`        | `event.orderservice.orderdeleted`        | `orderId, orderNumber, customerId, reason`                                                               |
| `OrderExpiring`       | `event.orderservice.orderexpiring`       | `orderId, orderNumber, customerId, expirationDate, daysUntilExpiration`                                  |
| `OrderUnclosed`       | `event.orderservice.orderunclosed`       | `orderId, orderNumber, reason`                                                                           |
| `OrderUpdated`        | `event.orderservice.orderupdated`        | `orderId, orderNumber, updatedFields`                                                                    |
| `OrdersClosedBatch`   | `event.orderservice.ordersclosedbatch`   | `orderIds, count`                                                                                        |
| `OrdersUnclosedBatch` | `event.orderservice.ordersunclosedbatch` | `orderIds, count, reason`                                                                                |

Common `IntegrationEvent` metadata (`eventId`, `occurredOn`, `sourceService`, `correlationId`) is also included for tracing and de-duplication.

## Sepidar integration

This service supports two providers for Sepidar integration:

### SepidarRest (default)

- Uses shared `HttpClientRestExtension` injected as `IHttpRestClient`.
- `OrderService.Infrastructure.SepidarRest` calls `/v1/api/...` routes on SepidarGateway.
- Supports full CRUD operations via REST API.
- In `SepidarRest` mode, SQL-backed optional persistence is ignored so service startup does not require SQL Server availability.
- `Me/Orders` and phone-based create flows resolve the current customer through the cache-backed `CustomerService` `ByPhone` endpoint.
- When order creation omits `CustomerId`, the service resolves or creates the customer via CustomerService using billing/customer info before persisting the order.

### SepidarDB

- Direct SQL Server access for Sepidar quotation reads and writes.
- `OrderService.Infrastructure.SepidarDB` persists quotations and items; for a Woo-origin quotation, when the customer enables `QuotationCommissionBroker`, it also writes the configured share to `SLS.QuotationCommissionBroker` in the same transaction.
- Upstream may include optional `ProductCode` beside `ItemId`. When present, it is verified through Catalog before customer creation or quotation persistence; unresolved/inactive codes are rejected instead of being passed raw to `ItemRef`. Omitting it preserves legacy callers.
- The broker resolves from the Consul-provided detailed-account code to one active `GNR.Party` marked `IsBroker`; missing or ambiguous mapping fails the whole transaction.
- All new Sepidar identifiers, including the broker-row ID, come from `FMK.spGetNextId` through `SepidarDbWriteCoordinator`.

# To switch providers, set `SERVICE_PROVIDER=SepidarDB` in `.env` or `ServiceProvider:DefaultProvider` in `appsettings.json`.

- This service uses the shared extensions only:
  - `shared/HttpClientRestExtension` injected as `IHttpRestClient`.
  - `OrderService.Infrastructure.Sepidar.SepidarClient` that reads `SEPIDAR_BASE_URL` and calls `/v1/api/...` routes on SepidarGateway.
- Minimum data required to create a Sepidar quotation:
  - `CustomerId` (or billing/customer info with a valid phone so the service can resolve/create the customer), `CurrencyId`, `SaleTypeId`
  - Item-level: `ItemId` and `StockId` are required
  - `AddressId` is required for `CodPost` delivery
- `Rate` is currently sent as a fixed value of `1` in the Sepidar request payload.
- SepidarGateway requires device registration before the first order create; otherwise it returns `400`.
  - Use `scripts/device-register/register.sh` (SuperAdmin required)
  - Or `POST /gateway/v1/api/Devices/Register`

## Purpose

This document provides operational and integration guidance for `OrderService`.

## Scope

- Service behavior overview
- Configuration and usage guidance
- Validation and troubleshooting references

## Prerequisites

- Required runtime dependencies are installed
- Required environment variables are configured
- Required service access is available

## Run / Usage

- Use the run commands and endpoint examples already documented in this file

## Validation / Verification

- Validate documented flows against the current implementation and `scripts/docs/audit.sh`

## Troubleshooting

- Check service logs, configuration values, and dependency connectivity first

## Change Log

- 2026-10-02: Documented the customer-configured Woo quotation intermediary/share write and the SepidarDB stored-procedure ID allocation path.
- 2026-05-29: Order creation now resolves/creates a customer in Sepidar when `CustomerId` is missing (using billing/customer info) before persisting the order.
- 2026-04-23: Fixed `Customer/ByPhone` parsing for order self-service flows so canonical direct DTO responses no longer produce false empty results.
- 2026-04-23: Clarified that `SepidarRest` startup ignores SQL-backed optional persistence and continues to rely on centralized runtime bootstrap via `AddConfigLoaderExtension(...)`.
- 2026-03-29: Standard sections added to align the README with repository documentation governance.

## Ownership

- OrderService team
