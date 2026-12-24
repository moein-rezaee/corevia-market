# Customer Service — Agent Guide (AI-Facing)


Purpose
- Authoritative guide for agents working within `CustomerService/*`. Follow the root-level AGENTS.md for global conventions; this file adds concrete, service-specific rules and checklists.

Scope & Architecture
- Projects: `CustomerService.Api` | `.Application` | `.Domain` | `.Infrastructure`
- Assembly markers: define `AssemblyMarker` per project; scanners must reference these markers (MediatR, FluentValidation, etc.).
- Never use fully-qualified type names; add `using` and reference short names.

Program.cs (Api)
- Load env: `DotNetEnv.Env.Load()`.
- Register: `AddControllers()`, `AddEndpointsApiExplorer()`.
- Shared extensions (required): `builder.AddLoggingExtension()`, `services.AddErrorHandling()`, `services.AddSwaggerExtension(...)`, `services.AddHttpClientRestExtension(...)`, `services.AddCacheExtension(...)`, `services.AddDataSyncExtension(...)`.
- Service wiring: `services.AddCustomerInfrastructure(builder.Configuration)`.
- MediatR: `RegisterServicesFromAssembly(typeof(CustomerService.Application.AssemblyMarker).Assembly)`.
- FluentValidation: `AddValidatorsFromAssemblyContaining<Application.AssemblyMarker>()` + `AddFluentValidationAutoValidation()`.
- CORS default allow any; tighten if needed.
- HTTPS redirection must be conditional (enable only if `ASPNETCORE_URLS` contains https).
- Middleware order: `UseSwaggerExtension(...)`, `UseLoggingExtension()`, `UseErrorHandling()`, optional `UseHttpsRedirection()`, `UseCors()`, `UseAuthorization()`, `MapControllers()`.
- Root GET `/` returns plain-text status with service name, environment, port, Swagger URL (`/swagger/index.html`), base API prefix `/v1/api`, and current UTC.

Routing & Payloads
- Prefix `v1/api` is lowercase; other segments PascalCase.
- Controllers use `[Route("v1/api/[controller]")]`; actions PascalCase.
- GET responses must hydrate relationships: `Address` embeds `City`, `City` embeds `Province`, `Province` embeds `Country`. Avoid duplicating raw keys beside hydrated objects.
- Create responses: return only `{ id }` where `id` is the mapped BusinessId (GUID). Do not return full DTOs on create.
- Update responses: return HTTP 204 No Content on success; no response body.

Business Rules (Customers)
- BusinessId policy: generate stable IDs via helper – `sepidar:{entity}:{id}` -> MD5 -> GUID string (see `SepidarBusinessId`). Expose BusinessId-based GUIDs externally; do not leak raw upstream numeric IDs.
- Category linking: when `GroupingRef` exists, resolve to `CustomerCategory` and expose `Category` plus `CategoryBusinessIds` (single-element array). Do not expose `GroupingRef` in API contracts and do not persist it in the domain.
- Write contracts: use a single `CategoryId` (GUID) to link a customer to a category. This maps to Sepidar `GroupingRef` under the hood. Do not accept arrays (no `CategoryIds`).
- Category flags: `IsDefault` is not modeled in this service. Ignore/remove any `IsDefault` from requests or upstream. `CustomerCategory` and all DTOs/commands exclude this field.
- CustomerCategory fields: persist and expose only `Title` (string) and `Code` (long). Do not surface legacy `Description`/`IsDefault` fields from Sepidar.
- Category write operations (create/update/delete) are intentionally unavailable until Sepidar supports them. Command handlers must throw `NotImplementedFeatureException` so the API responds with HTTP 501 (`feature_not_implemented`).
- Phones: if upstream `PhoneNumber` exists, synthesize one primary phone for the customer (stable BusinessId derived from customer id); else an empty list.
- Addresses: every address DTO must embed hydrated `City -> Province -> Country`. Do not surface redundant top-level country/province alongside nested data.
- Create/Update contracts: do not accept `Addresses` or `Phones` arrays in customer create/update. On create, send empty `Addresses` upstream. On update, preserve and send existing addresses if any; otherwise send empty.
- Address mutations must fetch the latest customer, merge the new/updated address, and call `UpdateCustomer`. Postal codes must be unique across all customers; duplicate codes trigger `duplicate_address_postal_code`.
- Unsupported ops: Creating/updating/deleting countries/provinces/cities are not supported; return concise `BadRequestException` codes/messages.

Upstream: Sepidar Gateway
- Use shared HttpClientRest; never `new HttpClient`.
- Default headers via env when needed, e.g. `HttpClientRest__DefaultHeaders__Authorization=Bearer <TOKEN>`, optional `HttpClientRest__DefaultHeaders__X-DEVICE-CODE=<DEVICE_CODE>`.
- Upstream endpoints consumed (only these):
  - Customers: `GET /v1/api/Customers`, `GET /v1/api/Customers/{CustomerID}`, `POST /v1/api/Customers`, `PUT /v1/api/Customers/{CustomerID}`
  - Categories: `GET /v1/api/CustomerGroupings`
  - Administrative divisions: `GET /v1/api/AdministrativeDivisions` (single source; split by Type)
- Do not wire unrelated upstream routes (Banks, Items, Quotations, Invoices, ...). Keep configuration isolated to what this service uses.
- `GET /v1/api/Customer/ByPhone/{phone}` with default `fresh=false` is a cache-backed hot path for Basket/checkout. It must not perform a full `GET /v1/api/Customers/{CustomerID}` call to SepidarGateway.
- Only explicit fresh lookups (`fresh=true`, including signup/profile flows that need the freshest upstream state) may refresh the customer list and attempt full customer hydration from SepidarGateway.

Geographic Divisions — Rules & Pitfalls
- Single upstream source: `GET /v1/api/AdministrativeDivisions` provides Country/Province/City.
- Supported payload shapes:
  - Flat array with discriminator: `DivisionID`, `Title`, `Type`, `ParentDivisionRef` (observed in production).
  - Wrapped: `{ items: [...] }`, `{ value: [...] }`, or object with `Countries/Provinces/Cities` arrays.
- Type mapping: configure via `Sepidar:DivisionTypes` in `appsettings.json` (defaults Country=1, Province=2, City=3). Keep these non-sensitive defaults in appsettings; do not move to env.
- Parent resolution: for Provinces, resolve `CountryId` by walking ancestors; for Cities, resolve both `ProvinceId` and `CountryId` through `ParentDivisionRef` chain.
- Cache shape (required): store divisions as a concrete POCO, not tuples. Use `AdministrativeDivisionsCache { Country[], Province[], City[] }` to avoid serialization and generic-cast issues (Memory/Redis). Do not cache `ValueTuple` for multi-collection data.
- Warmup: `CustomerCacheWarmup` refreshes customers/categories; `AdministrativeDivisionsWarmup` refreshes countries/provinces/cities.
- Known pitfall (fixed): caching a `ValueTuple<IReadOnlyCollection<...>>` causes empty results under Memory/Redis. Always cache the POCO mentioned above.
- Address model rules:
  - Fields `GUID` and `PathRef` are not modeled or exposed in CustomerService; ignore upstream values.
  - Use `Address` (not `AddressLine`) across Domain/DTO/Contracts and map upstream `Address` to it.
  - Keep only `PostalCode` for GET payloads; do not surface `ZipCode`.
  - Accept and persist `IsMain` on create/update address endpoints (and nested customer create/update payloads).
  - Client payloads send business id as `Id` (not `BusinessId`) for update operations; contracts must accept `Id` and map it to the domain business id.
- Postal code prefix: Do NOT model `PostalCodePrefix` on `City` (Domain/DTO/Contracts). If upstream provides it, ignore it during mapping.

Infrastructure (Sepidar)
- Code locations:
  - `CustomerService/CustomerService.Infrastructure/Sepidar/SepidarClient.cs`
  - `CustomerService/CustomerService.Infrastructure/Cache/SepidarDataCache.cs`
  - `CustomerService/CustomerService.Infrastructure/Cache/Models/AdministrativeDivisionsCache.cs`
  - `CustomerService/CustomerService.Infrastructure/Sepidar/Mappers/*`
  - `CustomerService/CustomerService.Infrastructure/Sepidar/Models/*`
  - `CustomerService/CustomerService.Infrastructure/Sepidar/SepidarOptions.cs`

Caching & Sync
- Use `CacheExtension` via DI; prefer Redis in real environments. Encryption key via env when used.
- `SepidarDataCache` centralizes caching of customers, categories, and administrative divisions. Administrative divisions are cached using `AdministrativeDivisionsCache` (POCO with arrays) — never as tuples.
- Phone lookup defaults to the cached customer list/snapshot so dependent services are not blocked by SepidarGateway latency on synchronous checkout paths.
- `DataSyncExtension` schedules warmup via two jobs: `CustomerCacheWarmup` (default 1 minute) for customers/categories and `AdministrativeDivisionsWarmup` (default 12 hours) for geographic data. Job registration lives in Infrastructure DI.

Validation & Errors
- Strict FluentValidation for all inbound DTOs and MediatR requests.
- Register via `AddValidatorsFromAssemblyContaining<Application.AssemblyMarker>()` and enable `AddFluentValidationAutoValidation()`.
- Throw shared `ServiceException` derivatives (BadRequest/NotFound/ExternalServiceException, ...). Middleware emits ProblemDetails; never log secrets.

Configuration
- .env (Api) — bootstrap/runtime keys for centralized providers:
  - `ASPNETCORE_ENVIRONMENT`
  - `ASPNETCORE_URLS`
  - `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`
  - `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`
  - `CUSTOMER_APP_VERSION`
  - secret and sensitive runtime values must be provisioned in Vault, not kept in local `.env`.
- service discovery registration/health checks are operational Consul concerns and must not be persisted as CustomerService app-config keys.
- discovery consumer configuration for upstream services must be centralized under `ServiceDiscovery:Services`.
  - keep per-dependency entries under this subtree (for example `ServiceDiscovery:Services:<Dependency>`).
  - each dependency entry should define `ServiceName` and/or `ServiceNames` plus optional `Scheme`.
  - do not place discovery consumer keys under provider-specific sections such as `Sepidar:*`.
  - if discovery consumer config is defined, direct base-url secrets for the same dependency should be removed from Vault/local config unless an explicit fallback contract exists.
- appsettings.json — non-sensitive defaults only:
  - `Swagger: { Title, Description, Version }`
  - `HttpClientRest: { DefaultProvider, TimeoutSeconds, RetryCount, RetryBaseDelayMilliseconds }`
  - `DataSync:Jobs` entries for `CustomerCacheWarmup` and `AdministrativeDivisionsWarmup` with `{ IntervalSeconds, RunOnStartup, Enabled }`
  - `Sepidar: { TimeoutSeconds, CacheTtl { CustomersMinutes, CustomersSnapshotMinutes, CategoriesMinutes, CategoriesSnapshotMinutes, AdministrativeDivisionsMinutes, AdministrativeDivisionsSnapshotMinutes }, DivisionTypes { Country, Province, City } }`
- Single-source rule: hosts, ports, base URLs, and credentials come only from env; do not duplicate in appsettings.json.

Runtime Migration Evidence (Mandatory)
- CustomerService migration to centralized runtime is not complete unless all three are verified with runtime credentials:
  - Consul key read under `nikplus/online-shop/prd/customer-service` succeeds.
  - Vault read for `kv/data/nikplus/online-shop/prd/customer-service` returns `200`.
  - Consul discovery check for `customer-service` is `passing`.
- When server access is available, verification must run on the runtime host (for example over SSH using localhost provider endpoints).
- If these checks cannot run (missing access/credentials), mark migration as blocked/incomplete and do not report completion.

Docker & Compose
- File: `CustomerService/docker-compose.yml` runs the API only; attach to `online-shop` network.
- Load env via:
  - `env_file:
      - ./CustomerService.Api/.env`
- Include only required infra (e.g., Redis). Do not duplicate shared infra; use shared container names/hostnames.
- Bind-mount `CustomerService.Api/appsettings.json` and `.env` if local edits are required; persist data under `./data` beside the compose file for infra containers.

Controller Surface (internal API)
- Controllers: `Customer`, `CustomerCategory`, `Phone`, `Address`, `City`, `Province`, `Country`.
- Foldering: Features grouped by operation (`Commands/Create|Update|Delete`, `Queries/GetAll|GetPaged|GetById|Specific`). DTOs under `Dtos/`, mappers under `Mappers/`.

Acceptance Checklist
- [] Four projects exist and reference correctly
- [] Program.cs minimal and calls shared extensions
- [] Routing conforms (`/v1/api/<Controller>/<Action>` casing); no global lowercase URLs
- [] Swagger via shared extension; appsettings Swagger metadata present
- [] Root GET (`/`) returns service info + Swagger URL
- [] FluentValidation wired (AddValidatorsFromAssemblyContaining + AutoValidation)
- [] ErrorHandling + Logging wired (Add*/Use*)
- [] Assembly scanning uses project `AssemblyMarker`
- [] Env/appsettings align; no secrets or unused keys
- [] Only required upstream routes used; HttpClientRest default headers configurable via env
- [] Cache + DataSync registered; warmup present; TTL honored (customers/categories/divisions use `ICacheSnapshotService` for fallback snapshots)
- [] Docker compose runs service on `online-shop` network; Swagger reachable
- [] Documentation updated: `CustomerService/README.md`

Quick Commands
- Build: `dotnet build Corevia.sln -c Debug`
- Run (API): `dotnet run --project CustomerService/CustomerService.Api`
- Swagger: open `http://localhost:<port>/swagger/index.html` (port from `ASPNETCORE_URLS`)

Notes
- The upstream OpenAPI excerpt (Sepidar Gateway) informs only the subset listed in "Upstream endpoints consumed". Do not add unused configurations or providers to this service.

- Phone Types
- Field `Type` for phones is modeled as an enum in Domain (`CustomerPhoneType`) with values: `Mobile`, `Home`, `Work`, `Fax`, `Voip`, `Emergency`, `Other`.
- The field is nullable end-to-end. If not provided by the client or upstream, it remains null in responses (no defaulting).
- Contracts/DTOs expose `Type` as an enum; JSON uses integer values (enum underlying ints). Swagger shows integer with enum values. Clients must send numeric codes; no string names.
- Sepidar note: Upstream (Sepidar) does not supply phone types and may only return a single phone number per customer. The infrastructure synthesizes one primary phone with `IsPrimary = true` and `Type = null`. Do not infer/type-guess from number patterns; keep Type unset unless explicitly provided by a client or a richer provider.

<!-- SPEC_DRIVEN_BASELINE_2026_02_17 -->
## Spec-Driven Workflow (Baseline)

- Source of truth for specs:
  - Global and cross-service rules: `docs/specs/`
  - Service-specific specs: `<Service>/docs/specs/`
  - Frontend behavior/contracts: `../corevia-nikplus-ui/docs/specs/`
- Minimum required spec artifacts for each feature/change:
  - `overview.md` (business goal + scope)
  - `contracts.md` (HTTP/API payloads, status codes, errors)
  - `acceptance.md` (testable scenarios)
  - Optional: `changelog.md` for versioned contract changes
- Delivery rule:
  - No implementation PR is complete unless related specs are created/updated in the same change.
  - Agents must read related specs before editing code and must update specs when behavior changes.
- Agent role vs spec role:
  - AGENT files define execution behavior and coding guardrails.
  - Specs define product/API behavior contracts.
  - Agents do not replace specs; they execute according to specs.
- Runtime validation expectation:
  - For any endpoint/flow change, verify implementation, tests, and docs against `contracts.md` and `acceptance.md`.

<!-- SERVICE_SPEC_LOCATION_2026_02_17 -->
## Service Spec Location

- Service local specs live in `docs/specs/` under this service directory.
- For cross-service rules, follow root specs in `../docs/specs/`.
- If this service behavior changes, update both code and local specs in the same change.

<!-- CUSTOMER_SEPIDAR_INFRA_NOTES_2026_02_17 -->
## Customer Sepidar Infrastructure Notes

- Detailed Sepidar infrastructure constraints are maintained in this service root AGENTS file.
- Do not add a second AGENTS file under subfolders for this service unless a strict sub-scope is required.
- Keep Sepidar integration rules centralized here to avoid rule drift.

<!-- CHANGE_GOVERNANCE_BASELINE_2026_02_17 -->
## Change Governance (Mandatory)

- For every behavior/config/deployment change, evaluate version impact and bump versions when needed.
- Version bump policy:
  - Main environment files (real/main env, not example-only) must be updated when runtime behavior or deployment artifact changes.
  - Project file version metadata must be updated when release/version tracking requires it.
  - Environment version keys and project version values must stay synchronized.
- Spec-driven update policy:
  - If change affects behavior/contract/validation/error handling, update related specs in the same change.
  - If change affects implementation workflow/rules, update relevant AGENTS docs in the same change.
- Architecture and quality policy:
  - Keep implementation aligned with Clean Code principles.
  - Preserve Clean Architecture boundaries.
  - Support CQRS and Vertical Slice patterns simultaneously in service design.
  - Do not introduce changes that couple layers in a way that breaks these patterns.
