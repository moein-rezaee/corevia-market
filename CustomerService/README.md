[فارسی](./README.fa.md)

# Customer Service

> Pipeline Trigger: documentation-only update for deployment retry (2026-03-13).

Customer Service exposes customer, category, phone, address, and administrative division endpoints while integrating with Sepidar as the upstream source. The service keeps data warm in cache via a background synchronization job so read endpoints remain responsive even when Sepidar is slow or unreachable.

## Projects

- `CustomerService.Api` – ASP.NET Core Web API
- `CustomerService.Application` – CQRS + MediatR + FluentValidation
- `CustomerService.Domain` – Entities and ports
- `CustomerService.Infrastructure` – Sepidar adapter, caching, synchronization

## Configuration

### Provider Selection

The service supports two data providers:

1. **REST (default)** – Connects via SepidarGateway REST API. Suitable when Sepidar database is not directly accessible.
2. **Database** – Connects directly to Sepidar SQL Server database using EF Core. Provides faster queries without REST overhead.

Set `ServiceProvider:DefaultProvider` in `appsettings.json` to `SepidarRest` (default) or `SepidarDb`:

```json
"ServiceProvider": {
  "DefaultProvider": "SepidarRest"
}
```

### Environment variables (`CustomerService.Api/.env`)

| Key                                                             | Description                                                                                    |
| --------------------------------------------------------------- | ---------------------------------------------------------------------------------------------- |
| `ASPNETCORE_ENVIRONMENT`, `ASPNETCORE_URLS`                     | Runtime host environment and API binding                                                       |
| `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX` | Consul bootstrap connection and service config prefix (must resolve to `.../customer-service`) |
| `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`                | Vault bootstrap connection and service secret path (must resolve to `.../customer-service`)    |
| `CUSTOMER_APP_VERSION`                                          | Service runtime version consumed by startup/root endpoint and image tag                        |

Runtime-sensitive values (database/cache credentials, JWT secret, service-auth secret) are centrally managed in Consul/Vault and loaded via `AddConfigLoaderExtension(...)`.
Service discovery consumers are configured under `ServiceDiscovery:Services`. CustomerService resolves Sepidar and Identity endpoints from this subtree (standard naming format: `nikplus-prd-online-shop-node-port`) with runtime fallback lists via `ServiceNames`.
Service discovery is managed operationally in Consul agent/catalog registration and is not part of service application config keys.

### Appsettings defaults (`CustomerService.Api/appsettings.json`)

| Section                     | Keys                                                                                                  | Purpose                                                                                          |
| --------------------------- | ----------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------ |
| `Swagger`                   | `Title`, `Description`, `Version`                                                                     | Metadata consumed by `AddSwaggerExtension`                                                       |
| `HttpClientRest`            | `DefaultProvider`, `TimeoutSeconds`, `RetryCount`, `RetryBaseDelayMilliseconds`                       | Provider selection plus timeout/retry knobs for resilient Sepidar calls                          |
| `DataSync:Jobs`             | `CustomerCacheWarmup`, `AdministrativeDivisionsWarmup` (`IntervalSeconds`, `RunOnStartup`, `Enabled`) | Configure background jobs that refresh cached data                                               |
| `ServiceDiscovery:Services` | `Sepidar{ServiceName,ServiceNames,Scheme}`, `Identity{ServiceName,ServiceNames,Scheme}`               | Discovery consumer targets for upstream dependencies used by CustomerService                     |
| `Sepidar`                   | `TimeoutSeconds`, `CacheTtl.*`, `DivisionTypes`                                                       | Provider defaults for REST adapter (non-discovery behavior)                                      |
| `SepidarDb`                 | `ProviderName`, `CommandTimeoutSeconds`, `DivisionTypes`                                              | Direct database connection settings (used when `ServiceProvider:DefaultProvider` is `SepidarDb`) |
| `ServiceProvider`           | `DefaultProvider`                                                                                     | Provider selection: `"SepidarRest"` or `"SepidarDb"`                                             |

### Caching

This service uses the shared `CacheExtension` library. The default provider is selected via `Cache:DefaultProvider` in `appsettings.json`. Per-entity TTL defaults live under `Sepidar:CacheTtl`:

- `Cache:DefaultProvider`: `"Redis"` or `"Memory"` (default).
- When Redis is selected, configure via environment variables: `REDIS_HOST`, `REDIS_PORT`, optional `REDIS_USERNAME`, `REDIS_PASSWORD`. Optional `CACHE_ENCRYPTION_KEY` enables at-rest value encryption.
- If Redis isn’t configured or not selected, the in‑memory provider is used automatically.

### Administrative divisions

Sepidar may return geographic divisions either as a flat array with a `Type` discriminator or as separate `Countries/Provinces/Cities` arrays. The service supports both and lets you configure upstream type codes via `Sepidar:DivisionTypes` in `appsettings.json`:

```json
"Sepidar": {
  "DivisionTypes": { "Country": 1, "Province": 2, "City": 3 }
}
```

If your gateway uses other codes, set them here without redeploying code.

### HTTP error handling

When Sepidar returns non‑2xx responses with a JSON body, the service parses common shapes (`message`, `error.message`, ProblemDetails `title/detail`, and validation `errors`) and logs a concise message while throwing a typed `ExternalServiceException`. Background sync catches and logs these errors; the API remains up and responsive.

Copy `.env.example` into `.env` and adjust to your environment.

## Running locally

```bash
cd CustomerService/CustomerService.Api
dotnet restore
dotnet run
```

```bash
cd CustomerService
dotnet run --project CustomerService.Api/CustomerService.Api.csproj
```

The API will start on the port defined in `.env`. Swagger UI is available at `http://localhost:<port>/swagger/index.html`.

## Docker Compose

```bash
docker compose -f ../corevia-legacy/prod/redis/docker-compose.yml -f CustomerService/docker-compose.yml up --build
```

## Background synchronization

Two background jobs keep Sepidar data warm:

- `CustomerCacheWarmup` (default every 60 seconds) refreshes customers and categories.
- `AdministrativeDivisionsWarmup` (default every 12 hours) refreshes countries, provinces, and cities.

## Main endpoints

### Pagination limits

### Customer (queries only)

- `GET /v1/api/Customer/Paged?pageNumber=&pageSize=` – Paged list across both types
- `GET /v1/api/Customer/{id}` – Retrieve by business id
- `GET /v1/api/Customer/ByPhone/{phone}` – Find by phone number. The default path (`fresh=false`) is cache-backed for checkout and does not full-hydrate through SepidarGateway; callers that need upstream freshness can pass `fresh=true`.

### RealCustomer (individual customers)

- `POST /v1/api/RealCustomer` – Create real customer (returns `{ id }`); requires SuperAdmin or M2M `customer.write` scope
- `PUT /v1/api/RealCustomer/{id}` – Update real customer metadata (204 No Content)
- `DELETE /v1/api/RealCustomer/{id}` – Proxies delete (Sepidar currently rejects deletion)
- `GET /v1/api/RealCustomer/Paged?pageNumber=&pageSize=` – Paged list of real customers. Sorting is customizable per endpoint via `sortBy` and `sortDirection`. Allowed `sortBy` values for real customers: `FirstName`, `LastName`, `Code`, `NationalId`, `Title` (default: `FirstName`).
- `GET /v1/api/RealCustomer/{id}` – Retrieve a single real customer

### LegalCustomer (corporate customers)

- `POST /v1/api/LegalCustomer` – Create legal customer (returns `{ id }`)
- `PUT /v1/api/LegalCustomer/{id}` – Update legal customer metadata (204 No Content)
- `DELETE /v1/api/LegalCustomer/{id}` – Proxies delete (Sepidar currently rejects deletion)
- `GET /v1/api/LegalCustomer/Paged?pageNumber=&pageSize=` – Paged list of legal customers. Sorting is customizable per endpoint via `sortBy` and `sortDirection`. Allowed `sortBy` values for legal customers: `CompanyName`, `Title`, `Code`, `EconomicCode` (default: `CompanyName`).
- `GET /v1/api/LegalCustomer/{id}` – Retrieve a single legal customer

Additional controllers exist for categories (`/v1/api/CustomerCategory`), phones (`/v1/api/Phone`), addresses (`/v1/api/Address`), cities (`/v1/api/City`), provinces (`/v1/api/Province`), and countries (`/v1/api/Country`). For write operations, behavior depends on the configured provider: `Database` supports category create/update/delete, while `Rest` returns provider-level `BadRequest` for unsupported category writes.

### Province

- `GET /v1/api/Province` – Cached list of provinces (for legacy clients)
- `GET /v1/api/Province/{id}` – Province by GUID

Refer to Swagger for the full contract.

### Contract notes

- Sorting parameters:
  - `/v1/api/Customer/Paged`: `sortBy` supports `FirstName`, `LastName`, `CompanyName`, `Code`, `NationalId`, `EconomicCode`, `Title` (default: `FirstName`).
  - `/v1/api/RealCustomer/Paged`: `sortBy` supports `FirstName`, `LastName`, `Code`, `NationalId`, `Title` (default: `FirstName`).
  - `/v1/api/LegalCustomer/Paged`: `sortBy` supports `CompanyName`, `Title`, `Code`, `EconomicCode` (default: `CompanyName`).
- The service enforces unique `NationalId` values among real customers and unique `EconomicCode` values among legal customers.

### Customer payload shape

- All read endpoints (`GET`) return fully expanded aggregates:
  - `Phones` is an array of phone objects (no standalone `PhoneNumber` field on the root).
  - `Addresses` is an array of address objects; each address exposes a single `City` object, and that city nests its `Province`, which nests its `Country`. No duplicate province/country fields live alongside the hierarchy.
  - `Category` is returned as a hydrated category object instead of only exposing `GroupingRef`.
- Write endpoints (`POST`/`PUT`) accept only scalar customer fields. Arrays `Addresses` and `Phones` are not accepted here and must be managed via their dedicated controllers.
  - Create: the upstream request is sent with an empty `Addresses` array.
  - Update: if the customer already has addresses, those existing addresses are sent; otherwise, an empty array is sent.

### Identifier conventions

- All endpoints expose only `Id` as GUID. This `Id` is the mapped BusinessId (deterministic GUID) and upstream numeric ids are never surfaced in contracts.
- Other resources (Category, Phone, Address, City, Province, Country) use numeric `id` (`{id:int}`) in routes.

# CI/CD Trigger

v1.0.18 - namespace fix

# Pipeline Trigger - 2026-02-02

<!-- OPS_BASELINE_2026_02_17_EN -->

## Operations Baseline (2026-02-17)

- Docker restart policy is standardized to `restart: always` in service compose files.
- Service limits are controlled in compose (`deploy.resources.limits`) and must stay aligned with production behavior.
- For production maintenance and cleanup, use `scripts/cleaner/remote-cleaner.sh` from local to run commands on the server.
- Recommended periodic check:
  - `./scripts/cleaner/remote-cleaner.sh status`
  - `./scripts/cleaner/remote-cleaner.sh once`

## Purpose

This document exists to provide actionable, up-to-date guidance for this component.

## Scope

This document covers operational usage, maintenance expectations, and integration boundaries.

## Prerequisites

- Required runtime dependencies are installed.
- Required environment values are configured.
- Required access permissions are available.

## Configuration

- Keep runtime-sensitive values in real/main environment files.
- Keep version values synchronized between project version source and main environment.

## Run / Usage

- Follow the commands and workflows already documented in this file.
- Use repository scripts where available.

## Validation / Verification

- Validate behavior with existing test/health-check commands.
- Validate docs quality with: `scripts/docs/audit.sh`.

## Troubleshooting

- Check service logs and recent config/version changes.
- Re-verify main environment values before rollback decisions.

## Change Log

- 2026-05-29: Allowed M2M tokens with `customer.write` to create real customers (`POST /v1/api/RealCustomer`) for downstream order flows.
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership

- Owner: Platform Engineering
