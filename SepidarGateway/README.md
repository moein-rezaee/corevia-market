[فارسی](./README.fa.md)

# SepidarGateway


SepidarGateway is a lightweight gateway for device registration and user login to Sepidar ERP, while transparently proxying several Sepidar REST endpoints via Ocelot.

## Routes

- Device registration + user login (internal gateway):
  - `POST /gateway/v1/api/Devices/Register`
  - Body: `{ "serial": "ABC123456" }`
- Health check:
  - `GET /gateway/v1/api/Health`
- Direct proxy to Sepidar (examples):
  - `GET /v1/api/General/GenerationVersion` → `/api/General/GenerationVersion` on Sepidar
  - Other routes per `SepidarGateway/SepidarGateway.Api/ocelot.json`

## Main Sepidar Models (PDF Summary)

Official source: `SepidarGateway/sepidar-e-commerce-web-service-v1.0.0.pdf`.

### Quotations

- List: `GET /v1/api/Quotations`
- Get by ID: `GET /v1/api/Quotations/{id}` (includes Items)
- Create: `POST /v1/api/Quotations/`
- Batch create: `POST /v1/api/Quotations/Batch/`
- Close/UnClose: `POST /v1/api/Quotations/{id}/Close/`, `POST /v1/api/Quotations/{id}/UnClose/`
- Delete: `DELETE /v1/api/Quotations/{id}`

### Invoices

- List: `GET /v1/api/Invoices/`
- Get by ID: `GET /v1/api/Invoices/{id}` (includes InvoiceItems)
- Create: `POST /v1/api/Invoices/`
- Batch create: `POST /v1/api/Invoices/Batch/`
- Create from quotation: `POST /v1/api/Invoices/BasedOnQuotation/`
  - Body: `{ "QuatationID": int }` (Sepidar's contract uses this spelling)

### Receipts

- Create from invoice: `POST /v1/api/Receipts/BasedOnInvoice/`

## Configuration

### appsettings.json (`SepidarGateway.Api/appsettings.json`)

| Section | Keys | Purpose |
| --- | --- | --- |
| `Sepidar:RegisterDevice` | `Endpoint`, `IntegrationIdLength` | Device registration endpoint and ID length |
| `Sepidar:UsersLogin` | `Endpoint` | User login endpoint on Sepidar |
| `Sepidar` | `GenerationVersion` | Sepidar generation version (default: 112) |
| `Cache` | `DefaultProvider` | Default: Redis |
| `HttpClientRest` | `TimeoutSeconds`, `RetryCount`, `RetryBaseDelayMilliseconds` | Timeout and retry for Sepidar calls |
| `Jwt` | `Issuer`, `Audience` | JWT validation metadata (non-sensitive fallback) |
| `Swagger` | `Enabled`, `Documents`, `Security`, `Ui` | Swagger behavior and UI fallback defaults |

These sections are intentionally retained as local non-sensitive fallback values. Centralized Consul values override them at runtime when provider access is healthy.

### Environment Variables (`SepidarGateway.Api/.env`)

| Key | Description |
| --- | --- |
| `ASPNETCORE_URLS` | Host/port binding (default `http://+:5090`) |
| `CONSUL_HTTP_ADDR` | Consul address for centralized config |
| `CONSUL_HTTP_TOKEN` | Consul ACL token |
| `CONFIG_CENTER_PREFIX` | Consul key prefix (service-scoped) |
| `VAULT_ADDR` | Vault address |
| `VAULT_TOKEN` | Vault token |
| `SECRET_STORE_PATH` | Vault secret path (service-scoped) |
| `SEPIDAR_GATEWAY_APP_VERSION` | Service version |

`LOGIN_USERNAME`, `LOGIN_PASSWORD`, `JWT_SECRET`, and `CACHE_ENCRYPTION_KEY` are sourced from Vault and must not be hardcoded in local `.env`.

## Dependencies

- Cache & encryption: `shared/CacheService` (CacheExtension) with default Redis provider
- HTTP upstream: `shared/HttpClientRestExtension` for Sepidar REST calls (timeout + retry)
- Sepidar logic: `shared/SepidarExtension` (`ISepidarClient` and related services)
- Logging, error handling, Swagger: `shared/Logging`, `shared/ErrorHandling`, `shared/Swagger`

## Running

### Local

```bash
cd SepidarGateway/SepidarGateway.Api
dotnet run
```

- Status: `http://localhost:5090/`
- Swagger: `http://localhost:5090/swagger`

### Docker Compose

The service is included in the root `docker-compose.yml`:

```bash
docker compose up --build
```

- Service: `sepidar-gateway` on `online-shop` network

## Error Model

Sepidar returns errors with the following structure:

```json
{
  "Error": {
    "Type": 0,
    "Message": "Error description"
  }
}
```

- Type 0: Business error
- Type 1: System error

Common status codes:
- `400`: Input/business error
- `401`: Token/access error
- `403`: Resource not accessible
- `404`: Entity not found
- `412`: Version mismatch
- `500`: Internal server error

## Default Port

- **5090** (HTTP, internal only)


## Purpose
This document provides operational and integration guidance for `SepidarGateway`.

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
- 2026-04-09: Runtime migration completed for SepidarGateway (ConfigLoader/Consul/Vault + CI shared provider flow).
- 2026-03-29: Standard sections added to align the README with repository documentation governance.

## Ownership
- SepidarGateway team
