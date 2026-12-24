[فارسی](./README.fa.md)

# Catalog Service

Catalog Service provides catalog read APIs (products, items, prices, units, sale types, currencies, stocks) using Sepidar-backed synchronized data.

## Projects

- `CatalogService.Api`
- `CatalogService.Application`
- `CatalogService.Domain`
- `CatalogService.Infrastructure`
- `CatalogService.Infrastructure.SepidarRest`
- `CatalogService.Infrastructure.SepidarDB`

## Runtime

- Default port: `5267`
- API prefix: `v1/api`
- Swagger: `/swagger/index.html`
- Authenticated Sepidar catalog requests use a 120-second timeout because the provider's item feed can be slow.

## Key Environment Keys (`CatalogService.Api/.env`)

- `ASPNETCORE_URLS`
- `ASPNETCORE_ENVIRONMENT`
- `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`
- `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`
- `SEPIDAR_BASE_URL` (compatibility fallback only)
- `IDENTITY_BASE_URL` (compatibility fallback only)
- `CATALOG_APP_VERSION`

Runtime-sensitive values (SQL Server, Redis, RabbitMQ, JWT, service-auth, MinIO, event-auth) must be provisioned in centralized providers and loaded through `AddConfigLoaderExtension(...)`.

SepidarDB retry settings (used when `ServiceProvider:DefaultProvider=SepidarDB`) live in `CatalogService.Api/appsettings.json`:

- `SepidarDb:Retry:RetryDelaySeconds`
- `SepidarDb:Retry:LogEveryAttempts`

## Change Tracking Event Publishing

- CT mappings for `INV.Item` and `INV.ItemStockSummary` are registered only for the `SepidarDB` provider.
- When `ServiceProvider:DefaultProvider=SepidarDB` and `CT:Enabled=true`, CatalogService uses SQL Server Change Tracking and publishes product-change integration events to EventBus (RabbitMQ). In `SepidarRest` mode, CT is not registered or started.
- CT retains only current-row change versions. It never enables SQL Server CDC or creates CDC capture jobs.
- SQL Server Express is supported directly by CT and requires no SQL Server Agent.
- CatalogService does not call any external service directly for this flow.
- Published event types:
  - `CatalogProductCreatedIntegrationEvent`
  - `CatalogProductUpdatedIntegrationEvent`
  - `CatalogProductBecameAvailableIntegrationEvent`
- Event payload includes optional `ImageUrl` (first resolved product media URL from MinIO).
- Event contract DLL is owned by CatalogService: `CatalogService/CatalogService.Contracts`.

## Product Endpoints

- `GET /v1/api/Product`
  - Paged products with filters and sorting.
  - Returns full catalog without implicit `IsActive`/`IsSellable`/`ItemType` filtering.
  - Products without prices are included with empty `Prices` and `MinPrice`/`MaxPrice` set to `null`.

  - Resolves supported product media on a cold media-cache miss so list cards can show images already available in MinIO.
- `GET /v1/api/Product/{id}`
  - Get a product by business `Id`.
- `GET /v1/api/Product/ByCode/{code}`
  - Get a product by product code.
- `GET /v1/api/Product/WithoutImageExcel`
  - Async report endpoint for products that have no resolved media.
  - Without `trackId`: if a job is running returns `pending`; otherwise starts a new job and returns `pending` with `trackId`.
  - With `trackId`: returns status (`pending` | `success` | `failed`), human message, and download URL when ready.
  - `GET /v1/api/Product/WithoutImageExcel/Download/{trackId}` downloads the generated `.xls` after success.
  - Protected by `CatalogServiceAccess` policy.
  - Uses cache-first media resolution and full background remote resolve for image counting.
  - Output columns:
    - Product Name
    - Product Code
    - Stock Quantity
    - Image Count

## Build

```bash
dotnet build CatalogService/CatalogService.Api/CatalogService.Api.csproj
```

## Run

```bash
dotnet run --project CatalogService/CatalogService.Api/CatalogService.Api.csproj
```

## Purpose

This document provides operational and integration guidance for `CatalogService`.

## Scope

- Service behavior overview
- Configuration and usage guidance
- Validation and troubleshooting references

## Prerequisites

- Required runtime dependencies are installed
- Required environment variables are configured
- Required service access is available

## Configuration

- Use the configuration sections already documented above as the source of truth
- Keep secrets in environment variables

## Run / Usage

- Use the run commands and endpoint examples already documented in this file

## Validation / Verification

- Validate documented flows against the current implementation and `scripts/docs/audit.sh`

## Troubleshooting

- Check service logs, configuration values, and dependency connectivity first

## Change Log
- 2026-05-14: Added SepidarDB wait/retry policy so catalog operations keep retrying during transient database outages.
- 2026-05-12: Product queries now return the full catalog; implicit visibility filters removed and price-less products included.
- 2026-04-14: Added CDC integration event publishing for product update changes (`CatalogProductUpdatedIntegrationEvent`).

- 2026-09-01: Paged product reads now resolve cold-cache product media; CatalogService version bumped to `1.2.29`.
- 2026-04-06: Added optional `ImageUrl` to published CDC product events using MinIO media resolution.
- 2026-03-29: Standard sections added to align the README with repository documentation governance.

## Ownership

- CatalogService team
