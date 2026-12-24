[فارسی](./contracts.fa.md)

# CustomerService Runtime Migration Contracts

## Real Customer Idempotency

- `POST /v1/api/RealCustomer` accepts `phoneNumber` and persists it through the Sepidar customer write flow.
- Before allocating any Sepidar identifiers, CustomerService checks existing real customers by exact national ID, phone, email, and exact first-name/last-name.
- A match returns the existing customer ID; no duplicate `ACC.DL` or `GNR.Party` row is created.
- If a matching `ACC.DL` title exists without a matching party, the existing `DLId` is reused instead of inserting a duplicate detail-ledger row.
- New identifiers continue to be allocated only by Sepidar `FMK.spGetNextId`.

## Local Audit Contract

- `appsettings.json` reviewed: yes (`CustomerService.Api/appsettings.json`)
- real `.env` reviewed: yes (`CustomerService.Api/.env`)
- `docker-compose.yml` reviewed: yes (`CustomerService/docker-compose.yml`)
- `Program.cs` reviewed: yes (`CustomerService.Api/Program.cs`)
- option classes reviewed: yes (`SepidarOptions`, `SepidarDbOptions`, `RestClientOptions`, provider policy options)
- unused/duplicate local keys removed: yes (local `.env` cleaned to bootstrap-only keys)

## Classification Contract

- Consul-managed config keys:
  - `service-provider/*`
  - `jwt/*`
  - `swagger/*`
  - `sepidar/*`
  - `http-client-rest/*`
  - `data-sync/jobs/*`
- Vault-managed secret keys:
  - `JWT_SECRET`, `SERVICE_AUTH_CLIENT_SECRET`
  - `SQLSERVER_*`
  - `REDIS_*`
  - `CACHE_ENCRYPTION_KEY`
- Sepidar REST endpoint resolution:
  - primary source: centrally-managed `ServiceDiscovery:Services:Sepidar:ServiceName` / `ServiceDiscovery:Services:Sepidar:ServiceNames`
  - standard discovery naming format: `nikplus-prd-online-shop-node-port`
  - fallback source: `SEPIDAR_BASE_URL` / `Sepidar:BaseUrl` from environment-loaded `IConfiguration`
- Identity Service endpoint resolution:
  - primary source: centrally-managed `ServiceDiscovery:Services:Identity:ServiceName` / `ServiceDiscovery:Services:Identity:ServiceNames`
  - standard discovery naming format: `nikplus-prd-online-shop-node-port`
  - fallback source: `IDENTITY_BASE_URL` / `ServiceAuth:IdentityBaseUrl` from environment-loaded `IConfiguration`
- Consul-managed discovery items:
  - service registration name: `customer-service`
  - service registration id: `nikplus-prd-online-shop-customer-service-5265`
  - service check id: `service:nikplus-prd-online-shop-customer-service-5265`
  - health check path `/health`
- local bootstrap-only keys retained:
  - `ASPNETCORE_ENVIRONMENT`
  - `ASPNETCORE_URLS`
  - `CONSUL_HTTP_ADDR`
  - `CONSUL_HTTP_TOKEN`
  - `CONFIG_CENTER_PREFIX`
  - `VAULT_ADDR`
  - `VAULT_TOKEN`
  - `SECRET_STORE_PATH`
  - `CUSTOMER_APP_VERSION`

## Authenticated Profile Read Contract
- `GET /v1/api/Me/Customer` defaults to `fresh=true` (distinct from the `ByPhone` contract's `fresh=false` default below): it is the user's own profile read, not a hot synchronous path like Basket checkout, so it can afford a bounded live-balance hydration attempt by default.
- `GET /v1/api/Me/Customer?fresh=false` may be passed explicitly to force the cache-only path when a caller does not need live balance.
- The `fresh=true` path here follows the same bounded-hydration rule as `ByPhone`'s `fresh=true` (see Data Contract Rule below): it must never trigger a full Sepidar customer-list refresh, only a targeted, time-budgeted single-customer hydration.

## Naming Contract

- Consul prefix: `nikplus/online-shop/prd/customer-service`
- Consul relative key examples:
  - `jwt/issuer`
  - `jwt/audience`
  - `service-provider/default-provider`
  - `sepidar/cache-ttl/customers-minutes`
  - `http-client-rest/timeout-seconds`
- Vault secret path: `nikplus/online-shop/prd/customer-service`
- Vault secret key examples:
  - `JWT_SECRET`
  - `SERVICE_AUTH_CLIENT_SECRET`
  - `SQLSERVER_PASSWORD`
  - `REDIS_PASSWORD`
- Discovery service name / health path:
  - `customer-service` / `/health`
  - discovery registration is operational (Consul agent/catalog), not an app-config key set under service prefix.

## Execution Order Contract

- Local cleanup is completed before centralized provisioning: yes (repo state updated first).
- Consul config, Vault secrets, and discovery registration are created/updated before any CI/CD change: mandatory operational gate.
- Provider readability and discovery health are verified before CI/CD change: mandatory operational gate.
- CI/CD edits are blocked until centralized provisioning and readability/health checks pass: enforced by checklist and this contract.
- CI variables for provider bootstrap use shared generic keys (`CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`) without per-service duplicates: yes.
- Service-specific Consul/Vault prefix/path is derived in deploy job from shared base path plus service suffix: yes (`.../customer-service`).

## Bootstrap Order Contract

- Base configuration sources are added before `AddConfigLoaderExtension(...)`: yes.
- `AddConfigLoaderExtension(...)` executes before options binding: yes.
- `AddConfigLoaderExtension(...)` executes before config-dependent service registration: yes.
- Services/extensions that depend on centralized values:
  - `JwtSecurityExtension`
  - `HttpClientRestExtension`
  - `CacheExtension`
  - `ServiceAuthExtension` via SepidarRest provider wiring
  - provider-selection/options in `AddCustomerInfrastructure`

## Authorization Scope Contract

- Customer authorization policies accept only dot-separated scope names.
- Scope claims may be provided as a single space-separated `scope` claim or as multiple `scope` claims.
- Supported scopes:
  - read: `customer.read`
  - write: `customer.write`
  - self: `customer.self`
- `POST /v1/api/RealCustomer` must allow `CustomerWriteAccess` (SuperAdmin or M2M token with `customer.write`).

## Data Contract Rule

- External contracts must not leak provider/internal identifiers.
- Swagger payload schema must match actual HTTP payload.
- Customer lookup by phone must normalize ASCII, Persian, and Arabic-Indic digits to a canonical ASCII form before comparison.
- Administrative division cache responses must expose country, province, city, and parent references as CustomerService business ids. If Sepidar returns raw numeric provider ids during cache read or refresh, CustomerService normalizes them before returning address data to profile or basket consumers.
- `GET /v1/api/Customer/ByPhone/{phoneNumber}` defaults to `fresh=false` and is a cache-backed lookup contract for synchronous consumers such as Basket checkout. The default path must not perform full Sepidar customer hydration through `GET /v1/api/Customers/{CustomerID}`.
- `GET /v1/api/Customer/ByPhone/{phoneNumber}?fresh=true` (`forceRefresh` in `SepidarCustomerRepository`) may attempt a **targeted, time-budgeted** hydration of the specific requested customer (`TryHydrateWithBudgetAsync`, fixed budget, currently 4 seconds) when a caller explicitly requires fresher balance data.
- `fresh=true` must never trigger a full Sepidar customer-list refresh (`SepidarDataCache.RefreshCustomersAsync()`) as part of a single-customer lookup. That call re-pulls Sepidar's entire customer list with no bound of its own and can take minutes on a large tenant, which turns every `fresh=true` caller (including `Me/Customer`, which defaults to it) into a multi-minute stall -- this exact regression shipped and was fixed live in production; see `CustomerService/docs/specs/changelog.md` `1.0.23`. The customer list is refreshed only on its own TTL via the snapshot cache, never eagerly inside a per-customer lookup.
- If the cache-backed lookup finds a customer but the bounded hydration attempt is slow, fails, or exceeds its budget, the response must return the cached customer instead of blocking further -- for both `fresh=false` and `fresh=true` callers.
- Full Sepidar REST customer hydration must map the upstream `Email` field into CustomerService customer DTOs so profile reads after edit can display the saved email.

## Failure Handling Contract

- Missing required config behavior: centralized providers fallback to local values with explicit warning logs from `ConfigLoaderService`.
- Missing required secret behavior: centralized providers fallback to local values with explicit warning logs from `ConfigLoaderService`.
- `401/403` provider access behavior: warning logs + fallback path in bootstrap; operationally treated as migration failure gate.
- Invalid path/mount/prefix behavior: warning logs + fallback path in bootstrap; must be corrected before production migration sign-off.
- Discovery registration failure behavior: deployment/runtime validation fails checklist gate.
- Shared logging/error-handling paths used:
  - `builder.AddLoggingExtension()` + `app.UseLoggingExtension()`
  - `builder.Services.AddErrorHandling()` + `app.UseErrorHandling()`

## Verification Contract

- Provider readability verified with runtime credentials/tokens: Yes
- Injected keys verified in `IConfiguration`: `Program.cs` bootstrap order ensures injection path.
- Discovery registration verified in Consul: Yes
- Discovery operational identifiers verified in Consul: Yes (`ServiceID` and `CheckID`)
- Smoke-tested endpoint(s): `/` and `/health`, plus at least one auth/config dependent business endpoint.

<!-- CHANGE_GOVERNANCE_SPEC_2026_02_17 -->

## Change Governance Requirements

- Version bump evaluation is required for every change.
- If runtime/deployment behavior changes, update main environment version keys and project version metadata when applicable.
- Spec and implementation must be updated together when contracts/behavior/validation/error handling change.
- Implementation quality must preserve:
  - Clean Code
  - Clean Architecture boundaries
  - CQRS + Vertical Slice compatibility
