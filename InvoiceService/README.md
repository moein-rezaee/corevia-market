[فارسی](./README.fa.md)

# Invoice Service


## Responsibilities

- **Invoice Management**: Create, retrieve, and list sales invoices
- **Batch Operations**: Create multiple invoices in a single request
- **Receipt Management**: Create receipts based on invoices for payment recording

## Data Providers

The service supports two data providers for Sepidar integration:

| Provider | Description | Use Case |
|----------|-------------|----------|
| **SepidarRest** (default) | Connects via SepidarGateway REST API | Production, full CRUD operations |
| **SepidarDb** | Direct read-only access to SQL Server | Fast queries, reporting, no write support |

### Provider Selection

Set `ServiceProvider:DefaultProvider` in `appsettings.json` to `SepidarRest` (default) or `SepidarDb`:

```json
"ServiceProvider": {
  "DefaultProvider": "SepidarRest"
}
```

## CT Event Publishing

- CT mappings for `SLS.Invoice` and `RPA.ReceiptHeader` are registered in `InvoiceService.Infrastructure` through the new Kit CT extension.
- When `ServiceProvider:DefaultProvider=SepidarDB` and `CT:Enabled=true`, InvoiceService reads SQL Server Change Tracking and publishes approval events through EventBus for current rows in the configured approved state. In `SepidarRest` mode, CT is not registered or started.
- `CT:AutoEnable=true` automatically enables Change Tracking for the database and mapped tables on both SQL Server Express and full SQL Server, with bounded retention and cleanup. This path never enables or reads SQL Server CDC.
- The default approved state is `2`; override `InvoiceApproval:ApprovedStateRefs` in Consul/runtime config if the Sepidar installation uses another value.
- After approval, the mechanism is enabled only when one configured key exists in the invoice description: `POS_AND_PAYMENT_GATEWAY` for POS plus the future gateway/SMS path, `POS_ONLY` for POS only, or `RECEIPT_ONLY` for direct receipt creation without POS or gateway. For POS flows, each customer configures supported `{ Code, Type }` devices and a default device. With multiple devices, `POS_DEVICE:<code>` or an unambiguous `POS_TYPE:<type>` may be placed beside the execution key; with one device, the selector is optional. `RECEIPT_ONLY` creates the approved receipt so receipt CT and detailed-accounting deduction continue. If no key is present, only the invoice remains issued and the rest of the mechanism is inactive.
- The dependency-driven approval flow is: invoice approval CT -> `InvoiceApprovedIntegrationEvent` -> description-key routing -> invoice accounting voucher when enabled by customer policy -> approved `RPA.ReceiptHeader`/`RPA.ReceiptDraft` -> receipt accounting voucher -> approved-receipt CT -> `PaymentNoticeApprovedIntegrationEvent` -> final customer detailed-account deduction.
- For `ServiceProvider:DefaultProvider=SepidarDB`, every step validates its required predecessor; payment-notice processing never creates missing vouchers. Accounting resolves `ReceiptHeaderRef` to the invoice and customer, subtracts the persisted invoice `NetPrice` from `GNR.Party.CustomerRemaining`, and records an idempotency marker in `Corevia.InvoicePaymentNoticeAccountingApplied`. The REST provider does not register this direct DB accounting handler.
- Event auth is enabled with `AddServiceEventAuth()` and `ServiceAuth:EventAuthEnabled=true`.
- SQL Server, RabbitMQ, and service-auth credentials must come from Vault or environment secrets, not source config.

## Endpoints

### Invoices

| Method | Path | Description | Auth | Rest | DB |
|--------|------|-------------|------|------|-----|
| GET | \`/v1/api/Invoice/{id}\` | Get invoice by ID | Required | ✅ | ✅ |
| GET | \`/v1/api/Invoice/Paged\` | List invoices with filters | Required | ✅ | ✅ |
| POST | \`/v1/api/Invoice\` | Create invoice | Required | ✅ | ❌ |
| POST | \`/v1/api/Invoice/Batch\` | Create multiple invoices | Required | ✅ | ❌ |
| POST | \`/v1/api/Invoice/BasedOnQuotation\` | Create invoice from quotation | Required | ✅ | ❌ |
| POST | \`/v1/api/Invoice/BasedOnOrder\` | Create invoice from order (501) | Required | ❌ | ❌ |

### Me (Current User)

| Method | Path | Description | Auth |
|--------|------|-------------|------|
| GET | \`/v1/api/Me/Invoices\` | Get my invoices | Required |
| GET | \`/v1/api/Me/Invoices/{id}\` | Get my invoice by ID | Required |

### Receipts

| Method | Path | Description | Auth | Rest | DB |
|--------|------|-------------|------|------|-----|
| POST | \`/v1/api/Receipt/BasedOnInvoice\` | Create receipt from invoice | Required | ✅ | ❌ |

### POS Payment Webhook

| Method | Path | Description | Auth |
|--------|------|-------------|------|
| POST | \`/v1/api/PosPaymentWebhook/Confirm\` | Confirm successful POS payment and create the invoice receipt idempotently | `pos-service` M2M token with `invoice.payment.confirm` |
| POST | \`/v1/api/PosPaymentWebhook/Callback/{callbackToken}\` | Invoice-owned adapter for the current POS callback contract | Opaque one-time callback token |

## Configuration

### appsettings.json (non-sensitive)

```json
{
  "Swagger": {
    "Title": "Invoice Service API",
    "Version": "v1"
  },
  "Jwt": {
    "Issuer": "IdentityService",
    "Audience": "OnlineShop"
  },
  "Cache": {
    "DefaultProvider": "Redis"
  },
  "Sepidar": {
    "Cache": {
      "InvoicesMinutes": 10,
      "InvoicesSnapshotMinutes": 30
    }
  },
  "SepidarDb": {
    "ProviderName": "sepidar",
    "CommandTimeoutSeconds": 30
  },
  "ServiceProvider": {
    "DefaultProvider": "SepidarRest"
  },
  "HttpClientRest": {
    "TimeoutSeconds": 30,
    "RetryCount": 3,
    "RetryBaseDelayMilliseconds": 500
  }
}
```

### .env (secrets)

```env
ASPNETCORE_URLS=http://+:5272
INVOICE_APP_VERSION=1.0.124

# Sepidar REST API (used when ServiceProvider:DefaultProvider=SepidarRest)
SEPIDAR_BASE_URL=http://sepidar-gateway:5090

# SQL Server connectivity for Sepidar database provider (used when ServiceProvider:DefaultProvider=SepidarDb)
SQLSERVER_HOST=localhost
SQLSERVER_PORT=1433
SQLSERVER_USER=sa
SQLSERVER_PASSWORD=YourPassword
SQLSERVER_DB=sepidarDB

# JWT validation (must match IdentityService)
JWT_SECRET=9F58B7E0C3D44BB6AF1C4B9E7A3C2E8D5A6B1C9F0D2E4F6A8C0B2D4E6F8A0C1

# Redis cache
REDIS_HOST=redis
REDIS_PORT=6379
CACHE_ENCRYPTION_KEY=7c8f3a2e9d1b4c6e8f0a2b4d6e8f0a2c

# M2M authentication for protected service-to-service calls (CustomerService + SepidarGateway)
IDENTITY_BASE_URL=http://identity-service:5270
SERVICE_AUTH_CLIENT_ID=invoice-service
SERVICE_AUTH_CLIENT_SECRET=inv-s3cr3t-k3y-f0r-m2m-auth-2024
POS_BASE_URL=http://localhost:5273
INVOICE_BASE_URL=http://invoice-service:5272
```

`INVOICE_BASE_URL` must be reachable by POS. InvoiceService uses it to build the opaque callback URL sent to POS `/v1/api/pos/purchase/callback`.

## Projects Structure

- \`InvoiceService.Api\` - Controllers, contracts, Program.cs
- \`InvoiceService.Contracts\` - Integration event contracts
- \`InvoiceService.Application\` - CQRS handlers, DTOs, validators
- \`InvoiceService.Domain\` - Entities, ports (interfaces)
- \`InvoiceService.Infrastructure\` - Provider selection and common infrastructure
- \`InvoiceService.Infrastructure.SepidarRest\` - REST API provider via SepidarGateway
- \`InvoiceService.Infrastructure.SepidarDB\` - Direct SQL Server database provider (read-only)

## Sepidar Integration

### REST Provider (Default)

The service proxies the following Sepidar endpoints through SepidarGateway:

- \`GET /v1/api/Invoices/\` - List invoices
- \`GET /v1/api/Invoices/{id}\` - Get invoice details
- \`POST /v1/api/Invoices/\` - Create invoice
- \`POST /v1/api/Invoices/Batch/\` - Batch create invoices
- \`POST /v1/api/Invoices/BasedOnQuotation/\` - Create from quotation
- \`POST /v1/api/Receipts/BasedOnInvoice/\` - Create receipt

### Database Provider

Direct access to Sepidar SQL Server database:

- Table \`SLS.Invoice\` - Invoice header data
- Table \`SLS.InvoiceItem\` - Invoice line items
- Table \`TRS.Receipt\` - Receipt data (read-only)

**Note**: Database provider is read-only and returns 501 Not Implemented for all write operations.

## Running

### Local

```bash
cd InvoiceService/InvoiceService.Api
dotnet run
```

- Status: \`http://localhost:5272/\`
- Swagger: \`http://localhost:5272/swagger\`

### Docker Compose

```bash
cd InvoiceService
docker compose up --build
```

## Notes

- **BasedOnOrder**: Returns 501 Not Implemented as Sepidar does not support creating invoices directly from orders. Use \`BasedOnQuotation\` instead.
- **CustomerId filtering**: \`Me\` endpoints automatically filter by the current user's ID from JWT claims.
- **Customer lookup hot path**: \`Me/Invoices\` uses the cache-backed \`Customer/ByPhone\` contract and does not force \`fresh=true\` on every request.
- **Database Provider**: Use for fast read-only queries and reporting. Does not support cache warmup jobs.
- **REST Provider**: Use for production with full CRUD support and cache warmup.

## Purpose
This document provides operational and integration guidance for `InvoiceService`.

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
- 2026-04-23: Removed forced \`fresh=true\` from \`Me/Invoices\` customer lookups so invoice self-service uses the cache-backed customer snapshot path.
- 2026-03-29: Standard sections added to align the README with repository documentation governance.

## Ownership
- InvoiceService team
