[فارسی](./README.fa.md)

# Gateway


API Gateway for the OnlineShop ecosystem powered by Ocelot. All public traffic goes through the gateway at `http://localhost:5280` and routes to internal services under the shared `online-shop` network.

## How it works

- Per-service Ocelot route fragments live beside each service:
  - `IdentityService/ocelot.identity.json`
  - `OTPService/ocelot.otp.json`
  - `NotificationService/ocelot.notification.json`
  - `CustomerService/ocelot.customer.json`
  - `CatalogService/ocelot.catalog.json`
  - `BasketService/ocelot.basket.json`
  - `OrderService/ocelot.order.json`
  - `InvoiceService/ocelot.invoice.json`
  - `PaymentService/ocelot.payment.json`
- Gateway merges these files at startup and runs Ocelot with the combined configuration.
- Upstream routes preserve the `/v1/api/<Controller>/...` pattern.

## Swagger Aggregation

Gateway uses `MMLib.SwaggerForOcelot` for aggregating Swagger from all services:

- `SwaggerEndPoints` in `Gateway.Api/appsettings.json` defines all service swagger URLs.
- `SwaggerKey` in each `ocelot.*.json` must match the `Key` in Gateway's `SwaggerEndPoints` (all lowercase: identity, otp, customer, etc.).
- SepidarGateway is internal and excluded from Gateway Swagger (not exposed to clients).
- Ocelot route files stay in each service root and are mounted into Gateway container via docker-compose volumes.

## Configuration

### Appsettings (`Gateway.Api/appsettings.json`)

| Section | Keys | Purpose |
| --- | --- | --- |
| `Swagger` | `Title`, `Description`, `Version`, UI flags | Swagger metadata |
| `SwaggerEndPoints` | Array of services | Define Swagger URLs for each service |
| `Jwt` | `Issuer`, `Audience` | Token validation settings |

These sections are kept as non-sensitive fallback defaults. Centralized Consul values can override them at runtime.

### Environment Variables (`Gateway.Api/.env`)

| Key | Description |
| --- | --- |
| `ASPNETCORE_URLS` | Host/port binding for the API (default `http://+:5280`) |
| `CONSUL_HTTP_ADDR` | Consul address for centralized config |
| `CONSUL_HTTP_TOKEN` | Consul ACL token |
| `CONFIG_CENTER_PREFIX` | Consul key prefix (service-scoped) |
| `VAULT_ADDR` | Vault address |
| `VAULT_TOKEN` | Vault token |
| `SECRET_STORE_PATH` | Vault secret path (service-scoped) |
| `GATEWAY_APP_VERSION` | Service version |

`JWT_SECRET` is sourced from Vault and must not be hardcoded in local `.env`.

## Running

### Docker Compose

Gateway is included in the root `docker-compose.yml` via include:

```bash
docker compose up --build
```

After running, browse:
- Gateway status: `http://localhost:5280/`
- Gateway Swagger: `http://localhost:5280/swagger`

### Local Run

```bash
cd Gateway/Gateway.Api
dotnet run
```

## Connected Services

| Service | Port | SwaggerKey |
|---------|------|------------|
| Identity | 5270 | identity |
| OTP | 5254 | otp |
| Notification | 5260 | notification |
| Customer | 5265 | customer |
| Catalog | 5267 | catalog |
| Basket | 5269 | basket |
| Order | 5271 | order |
| Invoice | 5272 | invoice |
| Payment | 5273 | payment |

## Default Port

- **5280** (HTTP)


## Purpose
This document provides operational and integration guidance for `Gateway`.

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
- 2026-03-29: Standard sections added to align the README with repository documentation governance.

## Ownership
- Gateway team
