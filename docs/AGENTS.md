
﻿Agent Guide (AI-Facing)

Purpose and Scope

- This single document is the authoritative, root-level guide for any AI building or evolving code in this repository.
- It defines complete, opinionated checklists for:
  - Shared extensions (libraries) used by multiple services
  - New microservices (from scratch) with consistent architecture and conventions
  - Documentation auto-update behavior for AI agents
  - Markdown documentation governance and source maintenance
- Treat all items as hard requirements unless explicitly stated as optional.

## Documentation Auto-Update Agent (NEW)

This section defines behavior for Doc Agent, an AI agent that automatically updates documentation based on code changes.

### Activation Triggers
- `*.cs` file changes (backend)
- `*.ts`, `*.vue` file changes (frontend)
- `docs/**/*.md` direct edits
- Service spec changes
- Infrastructure config changes

### Auto-Update Scope

#### AUTOMATIC (Agent Can Update)
✅ Service README sections: Configuration, Prerequisites, Run/Usage
✅ API endpoint documentation (when route/params change)
✅ Service specs: overview.md, contracts.md, acceptance.md
✅ Changelog entries with timestamp
✅ Testing documentation (test frameworks, patterns)
✅ Architecture diagrams (if templated)
✅ Last Updated dates and metadata

#### MANUAL REVIEW REQUIRED (Agent Must Flag)
❌ Guidelines, standards, or policy changes
❌ Business logic documentation
❌ Integration guides for external partners
❌ Security-related documentation
❌ Cross-service coordination docs
❌ Agent rules (this section)

### Agent Rules

**Before Updating Any Doc:**
1. Verify bilingual pair exists (EN + FA)
2. Check required sections: Purpose, Scope, Prerequisites, Configuration, Run/Usage, Validation, Troubleshooting, Changelog, Owner
3. Validate Markdown syntax
4. Ensure reciprocal language links at top
5. Update metadata: Last Updated, Version (bump as needed)

**PR Generation:**
- Title: `docs: Auto-update [service] due to [change-type]`
- Mark as draft if uncertain
- Add `auto-docs` label
- Include validation checklist in description

**Documentation Validation:**
- Run `npm run build` before commit
- Fail if warnings or errors
- Verify build output

### Documentation Source Boundary

The repositories keep Markdown source and bilingual specifications. Publication is outside these source repositories; agents must run the documentation audit and shared knowledge-graph checks instead of a site build.

**Deployment:**
- On every PR: build all three and report errors
- On main merge: deploy to staging
- Daily: deploy to production (if no build errors)

---

Documentation Governance (Mandatory)

- Documentation baseline standard is defined in:
  - `docs/standards/DOCUMENTATION_STANDARD.md`
  - `docs/standards/DOCUMENTATION_STANDARD.fa.md`
- Any documentation change must satisfy:
  - bilingual pair (`.md` + `.fa.md`) for documentation files; `AGENTS.md` files are exempt,
  - reciprocal language links,
  - required sections for technical and operational docs,
  - synchronized updates with behavior/config/deployment changes.
- Validation command:
  - `scripts/docs/audit.sh`
- Release/version rule:
  - With any runtime/behavior/deployment change, update project version and main env version keys in the same change.
  - Update both English and Persian docs/specs together; partial language updates are not acceptable.

Global Conventions (Applies to Everything)

- Repo layout: per-service top-level folders and shared/ (libraries)
  - Each service lives at <Service>/<Service>.Api | .Application | .Domain | .Infrastructure
  - Do not use a root-level "src" folder for services (legacy layout)
- Configuration isolation: Each service's `appsettings.json` and `.env` must only contain keys used by that service. Do not keep provider secrets or settings of other services in a different service's config. Cross-service URLs live only in the consumer (e.g., `OTPService` holds `Notification:BaseUrl`).
  - No unused keys: If a service does not use a component, do not include its settings (in appsettings.json, `.env`, or compose). Examples:
    - If the service doesn’t use cache: no `Cache:` section in appsettings, no `REDIS_*` in `.env`, and no Redis service in compose.
    - If the service doesn’t send SMS: no `Sms:` section in appsettings, no `KAVENEGAR_*`/`FARAPAYAMAK_*` in `.env`.
  - Prefer per‑service `.env.example` for documentation; real `.env` must contain only keys actually used by that service.
- Target Framework: net9.0 (use multi-target net8.0 if consumers require)
- Microsoft.Extensions.\* packages: prefer 9.0.0 to match TFM
- Clean code: no commented/dead code, no XML Swagger comments in controllers or libraries
- Temporary artifacts: never leave behind temp files/folders. If a step creates temporary outputs (e.g., tmp*build*_, tmp\__, temp\_\*, names starting with ~, or files with .tmp/.temp), delete them before yielding. Keep the repo clean of ephemeral build/test artifacts at all times.
- Namespaces: use using statements; do not inline fully-qualified namespaces
  - Never reference types with fully-qualified names in code (e.g., IdentityService.Domain.Interfaces.IOtpClient). Always add the proper using and use the short type name. When you touch files, scan and fix such cases.
- Routing: every public route must begin with the lowercase version prefix `v1/api`; the remaining segments stay PascalCase
  - Example: /v1/api/Otp/Send, /v1/api/Otp/Verify
- Pagination: every paged endpoint validates `pageNumber >= 1` and `1 <= pageSize <= 100`; violations return HTTP 422 with `InvalidPageNumber` or `InvalidPageSize`
- Swagger: configured via shared/Swagger extension; Program.cs calls AddSwaggerExtension/UseSwaggerExtension and service-specific settings live in appsettings.json
- Swagger metadata (title/version/description/auth) must be supplied via each service's appsettings.json as valid local defaults; centralized Consul overrides are allowed via `ConfigLoaderExtension` when migration requires it. Avoid XML documentation files.
- Configuration: app loads `.env` via DotNetEnv, merges with `AddEnvironmentVariables()`, and may use `${ENV_VAR}` placeholders that the shared extensions resolve.
  - Runtime config/secret/discovery standard is mandatory across services:
    - `AddConfigLoaderExtension(...)` executes before options binding.
    - Non-sensitive centralized config is sourced from Consul via `ConfigCenterExtension`.
    - Secrets are sourced from Vault via `SecretStoreExtension`.
    - Secret key names must be UPPER_CASE with single underscores.
    - Consul stored keys use slash-separated kebab-case and must map to PascalCase section keys inside `IConfiguration`.
    - Service discovery entries are managed in Consul with service-level health endpoints.
    - Service discovery metadata is operational registration state and must not be modeled as service app-config keys under Consul config prefix.
    - `ASPNETCORE_ENVIRONMENT`, `ASPNETCORE_URLS`, and service `*_APP_VERSION` keys are env/bootstrap values and must not be moved to Consul app-config keys.
    - **Market default providers (hard rule, repeatedly restated by the repo owner — treat any deviation found in the repo as a bug to fix, not as an alternate valid state):**
      - For any service that integrates with the Sepidar ERP, the default `ServiceProvider:DefaultProvider` (or equivalent provider-selection key) is **`SepidarRest`**. `SepidarDB`/CT (Change Tracking) is the non-default alternate path and must never be wired unconditionally regardless of the selected provider (see the CT-provider-gating incident, `docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.md` Phase 1).
      - For any service with a switchable own-database provider, the default is **`Postgres`**. `SqlServer` is the non-default alternate path. (This does not apply to a service's connection to Sepidar's own native database, e.g. the `*.Infrastructure.SepidarDB` projects — that engine is fixed to SQL Server by Sepidar itself, not a Market choice.)
      - These are runtime defaults resolved from Consul first, then `.env`, then the C# code fallback (which itself must equal these values) — never a value hardcoded to differ in `appsettings.json`/`.env`. A checked-in `appsettings.json`/`.env` value that silently diverges from this default (even if Consul currently happens to override it in production) is a bug: fix the checked-in value, don't rely on Consul masking it. `appsettings.json`/`.env` are samples/templates only, never a source of truth.
      - Found and fixed once already: `IdentityService/IdentityService.Api/appsettings.json`'s `IdentityDb:Provider` was accidentally committed as `SqlServer` by an unrelated bulk commit and went unnoticed for months because Consul silently overrode it — see `docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.md` Phase 10 for the full incident record. Any AI agent editing provider-selection config or code must check the checked-in default against this rule before committing.
    - CI/CD must use one shared variable set for provider bootstrap across services:
      - `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`
      - per-service copies of these six variables are not allowed.
      - service-specific Consul/Vault prefix/path must be derived inside each deploy job from the shared base path + service suffix.
  - Runtime migration flow is mandatory for any onboarding/refactor to centralized config:
    - audit `appsettings.json`, real `.env`, `docker-compose.yml`, `Program.cs`, and option classes,
    - remove unused/duplicate local keys before migration,
    - classify values into Consul app-config, Vault secrets, or Consul service discovery operational registration,
    - after local cleanup/classification, create/update centralized Consul/Vault/discovery state before touching CI/CD pipeline or deploy scripts,
    - verify provider readability and discovery health with real runtime credentials before any CI/CD change,
    - CI/CD updates are blocked until centralized provisioning + readability/health checks pass,
    - verify real provider access using runtime tokens/credentials,
    - confirm the centralized values are injected into `IConfiguration`,
    - confirm service discovery registration + health status,
    - finish with a final local file cleanup so `appsettings.json`/`.env` no longer mirror centralized state unnecessarily.
    - when runtime host access exists, execute provisioning/verification on the actual host (for example over SSH), and validate providers via localhost endpoints on that host.
    - migration sign-off requires concrete verification evidence:
      - Consul key read success under service prefix,
      - Vault secret read success (`200`) on service path,
      - discovery health check in Consul with `passing` status.
    - if this evidence cannot be produced due to access/token limitations, migration must be explicitly marked incomplete/blocked.
    - default spec/checklist sources for this workflow are:
      - `docs/specs/_templates/runtime-migration-*`
      - `docs/RUNTIME_MIGRATION_CHECKLIST.md`
      - `docs/RUNTIME_MIGRATION_CHECKLIST.fa.md`
  - Failure handling for centralized runtime bootstrap must be explicit:
    - do not swallow provider/bootstrap failures silently,
    - use shared `Logging` for diagnostics,
    - use shared `ErrorHandling` exception patterns for human-readable, non-sensitive failures,
    - fail fast for missing required centralized values, `401/403`, invalid path/mount/prefix, or bootstrap order violations.
    - fallback to local non-sensitive defaults is allowed only when the service/shared spec explicitly defines the fallback behavior and operational reason.
    - fallback mode must emit observable warning/error logs and must never leak secret values.
  - Secrets (passwords, API keys, tokens) must be provided only via environment variables; appsettings.json should contain non-sensitive defaults only and must not include env-style placeholders.
  - Non-sensitive functional settings (timeouts, TTLs, feature toggles, scheduling intervals, pagination defaults, etc.) must live in `appsettings.json` (or typed options bound from it). Do not introduce `.env` keys for these values.
  - Hostnames, ports, base URLs, database names, and credentials are considered sensitive; store them only in environment variables and never in appsettings.json.
  - Do not duplicate configuration keys between appsettings.json and `.env`; choose a single source per key.
  - When reading environment-driven settings (hosts, ports, BaseUrls, credentials), access the env key directly (e.g., `configuration["OTP_BASE_URL"]`) since `Env.Load()` has already merged `.env` into configuration.
- Env keys: UPPER_CASE with single underscores; concise (1–3 words). Avoid duplication across keys; prefer a single source of truth.
  - Examples: `POSTGRES_HOST`, `POSTGRES_PORT`, `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `JWT_SECRET`, `REDIS_HOST`, `REDIS_PORT`, `REDIS_USERNAME`, `REDIS_PASSWORD`, `MINIO_ROOT_USER`, `MINIO_ROOT_PASSWORD`, `PGADMIN_DEFAULT_EMAIL`, `PGADMIN_DEFAULT_PASSWORD`, `CACHE_ENCRYPTION_KEY`, `KAVENEGAR_API_KEY`, `FARAPAYAMAK_USERNAME`, `FARAPAYAMAK_PASSWORD`, `FARAPAYAMAK_FROM`, `OTP_BASE_URL`, `NOTIFICATION_BASE_URL`.
  - Consistent prefix per component: use one canonical prefix for a given context (e.g., always `POSTGRES_*` for Postgres, not a mix of `PG_*` and `POSTGRES_*`). When renaming, update all references in code, appsettings, and compose.
  - Single-source rule: If an infra image already uses a key (e.g., `POSTGRES_DB/USER/PASSWORD`), reuse the same prefix for related keys (e.g., `POSTGRES_HOST`, `POSTGRES_PORT`). Do not introduce parallel aliases.
  - Dedup rule: Never define the same env key twice in a `.env`. Before adding/renaming env keys, grep the repo for similar keys and consolidate usages in code, appsettings, and compose.
  - All environment-dependent settings (hosts, ports, BaseUrls, secrets) come from `.env`. `appsettings.json` must not contain literal secrets or unused keys.
  - App versioning: each service uses a dedicated env key for its own application version (e.g., `IDENTITY_APP_VERSION`, `CATALOG_APP_VERSION`, `CUSTOMER_APP_VERSION`, `OTP_APP_VERSION`, `NOTIFICATION_APP_VERSION`, `GATEWAY_APP_VERSION`). Program.cs must read only that service-specific key when reporting the running version (root `/` endpoint) and fall back to `"0.0.0"` when it is missing. Do not cascade to other configuration keys (`APP_VERSION`, `App:Version`, etc.) for version resolution.
- Security: never log secrets; produce concise, non-sensitive error messages
- Security: never log secrets; produce concise, non-sensitive error messages
- Security (AuthN/AuthZ):
- Scope-Based Access Control (Domain Isolation):
    - `CustomerService` → `sepidar.customers.read`, `sepidar.customers.write`, `sepidar.common.read`
    - `CatalogService` → `sepidar.catalog.read`, `sepidar.common.read`
    - `OrderService` → `sepidar.orders.read`, `sepidar.orders.write`, `sepidar.common.read`
    - `InvoiceService` → `sepidar.invoices.read`, `sepidar.invoices.write`, `sepidar.common.read`
    - `identity.self`, `customer.self`, `basket.self`, `order.self`, `invoice.self`, `payment.self`
  - Sepidar boundary rule: only the domain wrapper services above may call SepidarGateway, and only inside their owned domain. Other services must call the relevant wrapper service (`CustomerService`, `CatalogService`, `OrderService`, `InvoiceService`) instead of SepidarGateway.
  - Checkout hot-path rule: Basket checkout must not synchronously depend on live Sepidar quotation creation. `OrderService` owns order intent creation and must decouple Sepidar quotation sync with idempotency, observable sync status, and retry/error metadata.
  - **Roles:**
- Business IDs in API payloads: when clients send resource identifiers that are domain business IDs, accept them under the canonical property name `Id` in request payloads. Do not require a separate `BusinessId` field in request contracts. Examples: address update payloads use `Id` for the business ID.
- Foreign-key business IDs in contracts:
- BusinessId generation (shared rule):
- Enums in Swagger: annotate every enum member with `Display(Name = "...")` (or equivalent) so generated Swagger descriptions list both numeric values and human-friendly labels. Ensure Swagger schemas surface the enum mapping so clients know which numeric value corresponds to which logical option.
- Enums in contracts:
- Documentation: keep README files current. With any change to a microservice, shared extension, or cross-cutting behavior, update the relevant README(s): per-service (`<Service>/README.md`), shared extension (`shared/<ExtensionName>/README.md`), and root `README.md`. Treat this as a hard requirement.
- Response payloads: For every GET endpoint, replace foreign-key fields with the fully hydrated related object (or list of objects) and avoid duplicating the raw key alongside the expanded object. Nested relationships must be expressed as tree structures (e.g., Address → City → Province → Country) without repeating the same entity at multiple levels.
  - In-service FK expansion rule: For keys whose target entity exists inside the same microservice, GET responses must embed the related object(s) instead of returning GUID fields. Do not include the raw GUIDs alongside the embedded objects. Create/Update commands and query filters continue to use GUIDs.
  - Example (CatalogService): Item embeds `PrimaryUnit`/`SecondaryUnit` (Unit) instead of `PrimaryUnitId`/`SecondaryUnitId`; Price embeds `SaleType`, `Item`, `Currency`, and `Unit` instead of their `*Id` fields. External references (e.g., `TracingId`, `CustomerCategoryId`) remain GUIDs.
- Provider-only flags: do not propagate upstream/provider-specific flags into domain/contracts unless they are confirmed business requirements. If a flag has no current use (e.g., a default marker), omit it entirely from entities, DTOs, and APIs.
- City objects follow a strict hierarchy: `City` embeds only its `Province`, and that `Province` embeds the `Country`. Do not surface redundant country fields (or fields such as postal code prefixes) directly on the city when the data already exists deeper in the tree.
- JSON edits: when adding/removing/editing JSON (e.g., `appsettings.json`, compose fragments), ensure syntax remains valid. Remove trailing commas on the previous/last property when deleting, and verify structure after edits. Do not leave dangling commas or empty sections.
- Validation: every inbound API contract (controllers and MediatR requests) must have strict FluentValidation rules; register validators via AddValidatorsFromAssemblyContaining<...>() and enable AddFluentValidationAutoValidation().
- Error handling: all APIs must reference shared/ErrorHandling, call AddErrorHandling() during service registration, and UseErrorHandling() in the middleware pipeline; application/infrastructure layers throw the shared ServiceException derivatives (BadRequestException, NotFoundException, UnauthorizedException, ExternalServiceException, etc.) so middleware can emit ProblemDetails responses and log errors without exposing sensitive data.
- Logging: all APIs must wire logging via shared/Logging (AddLoggingExtension/UseLoggingExtension) to ensure consistent console output, scopes, and correlation IDs.
- Many-to-many relationships: do not expose collections of related entity IDs (e.g., `scopeIds`, `permissionIds`, `roleIds`, `tenantIds`) directly on Create/Update request DTOs for the owning entity. Always model the join table as its own feature with dedicated endpoints:
- Assembly markers: define a dedicated `AssemblyMarker` class per project and use it for assembly scanning (MediatR, FluentValidation, etc.) instead of referencing random files.
- Assembly markers must be non-static reference types so AddValidatorsFromAssemblyContaining/assembly scanners can instantiate them.
- Request logging records exactly one entry per request (success info, client warning, or server error) with method, path, status, duration, correlation id; do not log sensitive data.
- Shared extensions: whenever a shared extension exists (ErrorHandling, Logging, Cache, Sms, etc.), services must call the provided Add*/Use* methods instead of duplicating configuration.
- Do not register shared extensions or include configuration sections when the service does not use them. Remove unused Cache/Sms/OTP/etc. settings from appsettings and avoid calling Add<ExtensionName>Extension().
- **Kit-First Rule (mandatory, hard rule):** if a `Corevia.Kit.*` package (or, during the shared→Kit transition, a `shared/*` extension) already exists for a concern, no service may hand-roll a local equivalent — not a parallel helper class, not a locally-invented exception type, not a bespoke HTTP/DB wrapper — even a small one. This applies whether or not the service already has the relevant extension wired in for another purpose. Before writing any new infra-adapter helper (HTTP client wrapper, connection-string builder, retry/resilience helper, serialization helper, etc.), search `shared/*` and `corevia-kit/packages/*` first; only write local code when nothing there covers it, and record why in the feature's spec. Violating this is treated as an incomplete implementation during review, not an optional cleanup. (Discovered in practice: four services each hand-rolled a near-duplicate `SepidarClient.cs` HTTP wrapper — one even inventing its own exception type — when `Corevia.Kit.Http`/`HttpClientRestExtension` already provided `IHttpRestClient`/`IHttpRestClientFactory` and `HttpRequestFailedException` for exactly this; see `corevia-kit/docs/specs/market-shared-documentation-migration-audit.md` for the full record and remediation plan.)
- Options: place feature-specific options inside the owning feature folder (e.g., <Service>.Application/Features/<Module>/Options); use <Service>.Application/Options/Common for cross-feature settings; keep shared extension options inside shared/<Extension>/Core/Options.
- Options classes must live under an `Options` folder (never `Settings`) and use the `*Options` suffix to aid discovery and DI registration.
- appsettings.json should include only non-sensitive defaults; remove keys entirely (do not leave blank strings) when values come from environment variables.
- Options folder structure: if an options class only relates to a specific entity/feature, place it under that feature (e.g., Options inside the feature folder); otherwise keep cross-feature options under <Service>.Application/Options/Common.
- Commerce flow (Basket → Order → Invoice → Payment):

Extensions (Libraries) -” Checklist and Rules

Foldering and Naming

- Location: shared/<ExtensionName>
  - Example: shared/SmsProvider, shared/CacheService
- Namespaces (RootNamespace in csproj):
  - SmsExtension._ for SMS, CacheExtension._ for Cache, etc.
- Subfolders (required where applicable):
  - Abstractions: public interfaces (e.g., ISmsProvider, ISmsProviderFactory, ICacheService, ICacheServiceFactory)
  - Core: Options (DefaultProviderOptions), factories (SmsProviderFactory/CacheServiceFactory), default decorators (DefaultSmsProvider), helpers
  - Providers (or Provider.\*): concrete implementations per external system

Design and DI

- Single entrypoint per extension:
  - public static IServiceCollection Add<ExtensionName>Extension(this IServiceCollection services, IConfiguration configuration)
  - All wiring, option binding, env placeholder expansion, and validation happen inside this method
- Factories and defaults:
  - Provide DefaultProviderOptions with string DefaultProvider (e.g., "Kavenegar"|"Farapayamak" or "Memory"|"Redis")
  - Provide Factory with Get(kind), GetDefault(), GetAll()
  - Provide DefaultXxxProvider that delegates to the selected concrete provider
- Register only configured providers (validate minimum required options)
  - SMS
    - Kavenegar requires ApiKey + Sender
    - Farapayamak requires Username + Password + From (map Senderâ†’From if only Sender provided)
  - Cache
    - Redis requires Host + Port (Username/Password optional)
- Fallbacks and errors:
  - Choose default provider from configuration; throw a clear exception if no usable provider is configured

Configuration Contracts (required)

- SMS
  - appsettings: Sms:DefaultProvider ("Kavenegar" | "Farapayamak")
  - env: KAVENEGAR_API_KEY, KAVENEGAR_SENDER, FARAPAYAMAK_USERNAME, FARAPAYAMAK_PASSWORD, FARAPAYAMAK_FROM
- Cache
  - appsettings: Cache:DefaultProvider ("Memory" | "Redis")
  - env: REDIS_HOST, REDIS_PORT, REDIS_USERNAME?, REDIS_PASSWORD?, INSTANCE_NAME?, DEFAULT_DATABASE?, CACHE_ENCRYPTION_KEY?

Clean Code and SOLID (extensions)

- SRP: each provider integrates one external system only
- OCP: add new providers by adding classes/registrations; avoid modifying existing behavior
- DIP: consumers depend on abstractions (ISmsProvider/ICacheService), not concretes
- Nullability enabled; implicit usings enabled; no commented code

Logging and Errors (extensions)

- Use ILogger in providers and factories (Debug on invocation; Error on failures)
- Do not log secrets; return concise error messages
- For sync SDKs, use Task.Run sparingly with cancellation tokens

Testing and Packaging (extensions)

- Provide a fake/in-memory provider for dev/test when feasible
- Optional: GeneratePackageOnBuild + package metadata for internal registry publishing

Extensions -” Acceptance Checklist (AI must verify)

- [] Folder at shared/<ExtensionName> created with Abstractions/Core/Providers/DependencyInjection.cs
- [] net9.0 TFM and Microsoft.Extensions.\* 9.0.0 in csproj
- [] DefaultProviderOptions + Factory + Default provider implemented
- [] Only validated providers registered; default selection implemented
- [] Add<ExtensionName>Extension expands ${ENV} and binds options
- [] Logging in providers/factory; no secrets in logs
- [] Sample consumer compiles and runs with this extension
- [] Documentation updated: `shared/<ExtensionName>/README.md` exists and reflects current behavior; root `README.md` updated if usage changes

HttpClientRestExtension Notes

- Default provider wraps `IHttpRestClient`/factory pattern; configure base URL and default headers through `HttpClientRest` options.
- Consumers must resolve `IHttpRestClient` (scoped) or `IHttpRestClientFactory` via DI; avoid manual `new HttpClient`.
- Leverage `DefaultHeaders` for Authorization (e.g., JWT Bearer) to keep Program.cs wiring minimal.

Microservices -” Checklist and Rules

Repository Layout per service

- <Service>/<Service>.Api (Web API)
- <Service>/<Service>.Application (CQRS, handlers, validators, app services)
- <Service>/<Service>.Domain (interfaces/contracts)
- <Service>/<Service>.Infrastructure (infra implementations; cross-cutting under shared)

Program.cs (Api)

- DotNetEnv.Env.Load() at start
- AddControllers(), AddEndpointsApiExplorer()
- AddSwaggerGen(options => options.ConfigureSwagger());
- Register only required shared extensions:
  - AddCacheExtension(builder.Configuration) only if the service uses caching
  - AddSmsExtension(builder.Configuration) only if the service sends SMS
- MediatR: RegisterServicesFromAssembly(typeof(AssemblyMarker).Assembly)
- FluentValidation: AddValidatorsFromAssemblyContaining<AnyValidator>() + AddFluentValidationAutoValidation()
- CORS default (loosen or tighten per service)
- app.UseSwagger(); app.UseSwaggerUI(...)
- HTTPS redirection must be conditional: enable only if serving HTTPS (e.g., when `ASPNETCORE_URLS` contains "https"). This ensures Swagger works in Docker (HTTP-only) and locally.
- app.UseHttpsRedirection() when applicable; app.UseCors(); app.UseAuthorization(); app.MapControllers()
- Root GET endpoint at `/` must return a concise plain-text status including: service name, environment, port, Swagger URL (`/swagger/index.html`), base API prefix, and current UTC time.
- app.UseSwagger(); app.UseSwaggerUI(-¦)
- app.UseHttpsRedirection(); app.UseCors(); app.UseAuthorization(); app.MapControllers()

Routing

- Prefix: lowercase "api" only; other segments are PascalCase
- Controllers: [Route("api/[controller]")]
- Actions: PascalCase (e.g., [HttpPost("Send")])
- Do NOT enable global LowercaseUrls

Swagger

- Centralized via shared/Swagger extension (no per-service manual Swagger wiring)
  - Shared extension handles AddSwaggerExtension/UseSwaggerExtension; service-level customization lives in the `Swagger` section of each service's appsettings or via additional filters registered through the extension.
  - Shared Swagger extension exposes default operation filters for null-safe defaults and consistent schema IDs.
  - Swagger must use convention-based operation filters (no XML comments):
    - `ResponseTypesOperationFilter`: auto-adds response types based on HTTP method (GET→200/404/500, POST Create→201/400/500, PUT→204/400/404/500, DELETE→204/404/500) plus 401/403 for [Authorize] endpoints
    - `PersianSummaryOperationFilter`: auto-generates Persian summaries from action/controller names using dictionary mappings
    - `EnumSchemaFilter`: ensures enums show both numeric values and Display names in Swagger
  - Swagger configuration in appsettings.json must follow this standard structure:
    ```json
    "Swagger": {
      "Enabled": true,
      "Documents": [{ "Name": "v1", "Title": "<Service> API", "Version": "v1", "Description": "..." }],
      "Security": { "EnableBearer": true, "Description": "JWT Authorization header using the Bearer scheme." },
      "Ui": { "Enable": true, "RoutePrefix": "swagger", "ExposeInProduction": true, "DisplayRequestDuration": true, "EnableFilter": true, "DefaultModelsExpandDepth": -1 }
    }
    ```
- No XML summary/response comments in controllers
- Gateway Swagger Aggregation:
  - Gateway uses `MMLib.SwaggerForOcelot` package for aggregating Swagger from all services
  - `SwaggerEndPoints` in Gateway's appsettings.json defines all service swagger URLs
  - `SwaggerKey` in each service's ocelot.\*.json must match the `Key` in Gateway's `SwaggerEndPoints` (use lowercase: identity, otp, notification, customer, catalog, basket, order, invoice, payment)
  - SepidarGateway is internal and excluded from Gateway Swagger (not exposed to clients)
  - Ocelot route files stay in each service root (e.g., `IdentityService/ocelot.identity.json`) and are mounted into Gateway container via docker-compose volumes

Application/Domain/Infrastructure separation

- Application: CQRS handlers thin; validators near DTOs; orchestration only
- Domain: pure contracts/interfaces; no infra dependencies
- Infrastructure: IO/DB integrations if not already in shared
- Provider-based ports and adapters
  - Provider capabilities:
    - **SepidarDB providers** (direct SQL Server access): Must implement ALL operations (Create/Update/Delete/Queries) directly against the database using EF Core.
    - **SepidarRest providers** (Web Service API): Read-only by design; command operations throw NotImplementedFeatureException because the upstream Web Service does not expose write endpoints.
- Foldering (strict): Under each Feature, group files by operation
  - Commands/Create|Update|Delete → place command + handler + validator for that operation inside its subfolder
  - Queries/GetById|GetPaged|GetAll|<FeatureSpecific> → each query + handler + validator inside its own subfolder
  - Keep DTOs and Mappers under Dtos/ and Mappers/
  - Namespaces remain `...Features.<Feature>.Commands` or `...Queries` to avoid churn; only the physical layout is stricter for discoverability

Using shared extensions

- Always use extension methods in Program.cs (AddSwaggerExtension/AddCacheExtension/AddSmsExtension)
- Default services:
  - ISmsProvider â†’ DefaultSmsProvider (selection via config)
  - ISmsProviderFactory for runtime selection (Get/GetDefault/GetAll)
  - ICacheService â†’ default selection; ICacheServiceFactory available

Service Configuration Contracts

- Cache: appsettings -> Cache:DefaultProvider; env -> REDIS_HOST, REDIS_PORT, REDIS_USERNAME?, REDIS_PASSWORD?, CACHE_ENCRYPTION_KEY?
- SMS: appsettings -> Sms:DefaultProvider; env -> KAVENEGAR*\* or FARAPAYAMAK*\*
- All environment values are read via IConfiguration; `${ENV_VAR}` placeholders are supported and expanded via the shared extensions.

Clean Code and SOLID (services)

- SRP/OCP/DIP enforced; controllers thin; no DI/config logic outside Program.cs and shared extensions
- No fully-qualified namespaces inline; always use using
- Nullability enabled; no commented code

Docker and Compose

- Dockerfile: place under <Service>/<Service>.Api; use sdk:9.0 and aspnet:9.0; restore by copying solution + csproj (<Service>/_ and shared/_), then copy source and publish
- Infrastructure environments live under `infrastructure/<Environment>/` (e.g., `../corevia-legacy/prod`). Inside each environment, every component has its own folder (Postgres, Redis, Minio, pgadmin, …) with a dedicated docker-compose.yml and co-located `.env`; microservice compose files must include only the env files they need (../corevia-legacy/prod/postgres/.env, ../corevia-legacy/prod/redis/.env, etc.) before their own.
  - When introducing another environment (e.g., staging), duplicate the folder pattern under `infrastructure/<NewEnvironment>/...`; do not place component folders directly under `infrastructure/`.
- Per-service docker-compose.yml: place under <Service>/ so each microservice runs standalone
  - Only keep settings for the service itself (appsettings/env for that service)
  - Declare depends_on for infra (e.g., redis). If the service needs another microservice, prefer including that service's compose via top-level include rather than duplicating its config
  - Use container hostnames for dependent URLs (e.g., http://notification-service:5260)
  - Cross-service URLs are not secrets; define them in `appsettings.json` of the consumer service (e.g., `"Otp": { "BaseUrl": "http://otp-service:5254" }`). Do not place such URLs in `.env` or remap them via compose `environment`.
  - Always load the service .env via env_file from the Api layer:
    env_file:
    - ./<Service>.Api/.env
  - Do not duplicate variables from .env in environment. Only keep entries in compose `environment:` that are NOT defined in the service `.env` (e.g., `ASPNETCORE_URLS` or truly dynamic overrides).
  - Rule: If a key exists in the service `.env`, do not repeat it under that service's compose `environment:`; rely on `env_file` to provide it. If an infra image (e.g., Postgres/Redis) expects specific env names (like `POSTGRES_DB`), define those exact keys directly in `<Service>.Api/.env` instead of remapping inside compose.
  - All usernames, passwords, tokens, and secrets must live in `.env` only. Never hardcode or redefine them under compose `environment:`.
  - Rule: If a key exists in the service `.env`, do not repeat it under that service's compose `environment:`; rely on `env_file` to provide it.
  - Persistent data must use bind mounts (no named volumes). Keep data under a `./data` folder that sits beside the compose file providing the mount. Examples:
    - Redis: `./redis/data:/data`
    - Postgres: `./postgres/data:/var/lib/postgresql/data`
  - For DB/Redis containers declared in a service compose, load only secrets (user/password and similar) from the Api layer `.env` via `env_file`, and map them to the container's expected env names. Avoid hardcoding secrets in compose. Example:
    - `env_file: ./<Service>.Api/.env`
    - Define directly in `.env`: `POSTGRES_DB=...`, `POSTGRES_USER=...`, `POSTGRES_PASSWORD=...` (do not remap from other keys)
  - Shared infra singletons: run only one instance of shared infra (Redis/Postgres) across the stack.
    - Use a single external docker network named `online-shop` and attach all services/infras to it.
    - Choose fixed container names (no product-specific prefixes) for shared infra and reuse them in all services' `.env`.
      - Redis: container_name `redis` → `REDIS_HOST=redis`
      - Postgres: container_name `postgres` → `POSTGRES_HOST=postgres`
      - Minio: container_name `minio` → `MINIO_SERVER_URL=http://minio:9000`
      - pgAdmin: container_name `pgadmin-service` (connect through `http://localhost:5050`)
    - Do not declare the same infra in multiple compose files; define it once and let others connect via the shared network/hostname.
    - Optionally guard infra services with Compose `profiles` (e.g., `profiles: ["infra"]`) to avoid accidental duplicate startup.
    - Distinguish DB instance vs DB name: All services point to the same Postgres instance (host `postgres`) but must use distinct `POSTGRES_DB` values per service (e.g., `identitydb`, `otpdb`, ...). Keep credentials in each service’s `.env`; do not hardcode them in compose.
- Root `docker-compose.yml` aggregates the default `prod` stack via `include` (infra + all services) for quick startup.
  - Manual control: you can still target specific subsets with explicit files, e.g., `docker compose -f ../corevia-legacy/prod/postgres/docker-compose.yml -f ../corevia-legacy/prod/redis/docker-compose.yml -f <Service>/docker-compose.yml up --build`.

Service Ports (Standard Allocation)
| Service | Port | Container Name |
|---------|------|----------------|
| Gateway | 5280 | gateway |
| Identity | 5270 | identity-service |
| OTP | 5254 | otp-service |
| Notification | 5260 | notification-service |
| Customer | 5265 | customer-service |
| Catalog | 5267 | catalog-service |
| Basket | 5269 | basket-service |
| Order | 5271 | order-service |
| Invoice | 5272 | invoice-service |
| Payment | 5273 | payment-service |
| SepidarGateway | 5090 | sepidar-gateway (internal) |

Microservice -" Acceptance Checklist (AI must verify)

- [] Four projects created under <Service>/<Service>.\* with proper references
- [] Provider projects created as separate Class Libraries (e.g., `<Service>.Infrastructure.SepidarRest`, `<Service>.Infrastructure.Postgres`)
- [] Program.cs minimal and calls shared extensions
- [] Routing conforms: /v1/api/<Controller>/<Action> with correct casing
- [] Swagger extension configured via shared AddSwaggerExtension/UseSwaggerExtension with appsettings-driven metadata
- [] appsettings.json contains Swagger section aligning with shared extension contract
- [] Root GET (`/`) responds with service info and Swagger URL
- [] FluentValidation validators exist for every request DTO; services register AddValidatorsFromAssemblyContaining<...>(), AddFluentValidationAutoValidation(), and shared AddErrorHandling()/UseErrorHandling() for consistent ProblemDetails responses
- [] Logging goes through shared Logging extension (builder.AddLoggingExtension(), app.UseLoggingExtension()).
- [] Assembly scanning (MediatR, FluentValidation, etc.) uses the project AssemblyMarker instead of arbitrary types.
- [] Appsettings + .env align with contracts; ${ENV} works via shared extensions
- [] Config isolation enforced: per-service `appsettings.json` and `.env` contain only that service's keys (no unused keys like `REDIS_*` when cache isn’t used); cross-service endpoints only in consumer services
- [] Build and run succeeds; Swagger is reachable
- [] Documentation updated: `<Service>/README.md` reflects endpoints, configuration, and run instructions; root `README.md` updated if cross‑cutting behavior changed

Customer Service - Blueprint and Rules

- Purpose: surface customer, category, phone, address, and administrative division data; Sepidar is the upstream source while the service maintains a warm cache.
- Controllers: `Customer`, `CustomerCategory`, `Phone`, `Address`, `City`, `Province`, `Country`; routes follow `/v1/api/<Controller>` with PascalCase segments after the prefix. `Phone` and `Address` exclude the `Customer` prefix.
- Features: CQRS handlers cover CRUD + `GetAll`, `GetPaged`, and entity-specific queries (e.g., `GetByPhone`, `GetCitiesByProvince`). Optional fields validate when supplied (PostalCode, NationalId, etc.).
- Anti-corruption: Infrastructure translates Sepidar DTOs into domain models and back; create/update operations refresh cache after successful API calls; unsupported operations throw `BadRequestException` with clear messages.
- Program.cs wiring: load env, add Logging/ErrorHandling/Swagger/Cache/DataSync/HttpClientRest, register `AddCustomerInfrastructure`, MediatR via `AssemblyMarker`, FluentValidation auto-validation, conditional HTTPS, default CORS, `/` root status endpoint.

AI Routine: Canonical Steps and Prompts

- When creating a new extension

  - Ask: Extension name? Required providers? Default provider? Config keys available? Any env names?
  - Create shared/<ExtensionName>/Abstractions|Core|Providers|DependencyInjection.cs
  - Implement Options, Factory, Default provider, concrete providers; bind options with ${ENV} expansion
  - Add csproj (net9.0; Microsoft.Extensions.\* 9.0.0) and verify build
  - Write/update docs: `shared/<ExtensionName>/README.md` and root `README.md` (usage, config, defaults)

- When creating a new microservice
  - Ask: Service name? Endpoints? Default SMS/Cache providers? Any external dependencies?
  - Create 4 projects under <Service>/<Service>.\* and wire references
  - Configure shared Swagger extension (AddSwaggerExtension/UseSwaggerExtension) and populate appsettings Swagger section
  - Add controllers with [Route("api/[controller]")] and PascalCase actions
  - Register AddErrorHandling()/UseErrorHandling and wire FluentValidation (AddValidatorsFromAssemblyContaining + AddFluentValidationAutoValidation)
  - Add an AssemblyMarker class in the Application project and use it for MediatR/FluentValidation assembly registration
  - Call AddLoggingExtension()/UseLoggingExtension so logging/correlation stay uniform
  - Wire AddCacheExtension/AddSmsExtension; validate configuration and run
  - Ensure docker-compose env_file entries include only the needed shared files (e.g., ../corevia-legacy/prod/postgres/.env, ../corevia-legacy/prod/redis/.env) ahead of the service .env so shared infra keys are available.
  - Before wiring shared extensions, verify the service actually uses them; omit AddCacheExtension/AddSmsExtension and related configuration when not needed.
  - Write/update docs: `<Service>/README.md` (endpoints, config, ports, run) and root `README.md` if needed

Don'ts for Agents

- Don't wire providers directly in Program.cs; always use Add<ExtensionName>Extension
- Don't enable global lowercase URLs; only the "api" prefix is lowercase
- Don't add XML summary comments or commented code
- Don't log sensitive values or hardcode secrets

Development & Testing Scripts

- Location: `/scripts/` folder contains utility scripts for development and testing
- **verify-user**: Script for authenticating a user and obtaining JWT tokens
  - Always use this script instead of manually copying OTP codes from logs
  - Usage: `cd scripts/verify-user && node index.js <phone_number>`
  - Default test phone: `09150501658`
- **otp-reader**: Script for reading OTP codes directly from Redis
  - Use when OTP codes are needed for debugging
  - Reads from Redis cache without needing to check service logs
- **device-register**: Script for registering devices with SepidarGateway
  - Used for Sepidar API authentication setup

Frontend-Backend Communication Rules

- Frontend (../corevia-nikplus-ui) must NEVER call SepidarGateway directly
  - SepidarGateway is an internal service (port 5090) not exposed to clients
  - All data requests from frontend must go through domain services (Customer, Catalog, Order, Invoice, etc.) via Gateway
  - Frontend → Gateway → Domain Service → (if needed) SepidarGateway → Sepidar ERP
- This ensures:
  - Proper caching layer is used
  - Business logic is applied
  - Consistent data transformation
  - Security controls are enforced

Cache-First Data Access Rules (for Sepidar-connected services)

- All Sepidar-connected services (Customer, Catalog, Order, Invoice) must read from cache first
  - Cache is populated by DataSyncExtension jobs
  - Direct Sepidar API calls should be avoided in query handlers
- When cached data is incomplete (missing fields like `AccountingRemainder`):
  - DO NOT create new bypass endpoints
  - DO fix the cache population or add targeted API calls in the repository layer
  - Pattern: Check cache → if specific field is null → fetch from detailed API → return enriched data
- Example (CustomerService):
  - Sepidar list endpoint `/v1/api/Customers` doesn't include `AccountingRemainder`
  - Sepidar single endpoint `/v1/api/Customers/{id}` DOES include `AccountingRemainder`
  - Solution: In repository, when `AccountingRemainder` is null, call single endpoint to get full data
- This ensures:
  - No proliferation of "bypass" endpoints
  - Cache remains the primary data source
  - Missing data is fetched on-demand without breaking cache architecture

Identity Service - Blueprint and Rules

- Purpose: OTP-based login, token issuance, refresh/blacklist, user storage
- Endpoints (routes under /v1/api/Identity):
  - POST Send: body { PhoneNumber }; calls OTPService /v1/api/Otp/Send
  - POST Verify: body { PhoneNumber, Code }; if valid ? FindOrCreateByPhone, issue { accessToken, refreshToken }
  - POST Refresh: body { RefreshToken }; rotates and returns new tokens
  - POST Logout: body { RefreshToken }; revokes refresh token and optionally blacklists current access token (via cache)
- Database (PostgreSQL):
  - Config keys: Database:Postgres: { Host, Port, Database, Username, Password }
  - Support ${ENV_VAR} placeholders; build connection string in Infra
  - Entities: User (Id, PhoneNumber, CreatedAt, UpdatedAt), RefreshToken (Id, UserId, Token, ExpiresAt, RevokedAt?)
  - EF Core with Generic Repository + UnitOfWork; EnsureCreated on startup (migrations optional)
- JWT:
  - Config: Jwt: { Issuer, Audience, Secret, AccessTokenMinutes, RefreshTokenDays }
  - Symmetric HMAC; do not log secrets; store/validate refresh tokens in DB
- OTP Integration:
  - Config: Otp:BaseUrl; call /v1/api/Otp/Send and /v1/api/Otp/Verify via HttpClient
- Cache (optional):
  - Use CacheExtension for blacklist/rate-limit; prefer Redis provider
- Program.cs wiring:
  - Env.Load(); Controllers/Swagger; AddCacheExtension if needed; register DbContext (Npgsql), repositories/UoW, OTP HTTP client; MediatR/FluentValidation; CORS; Swagger UI
- Seed data and roles:
- Compose:
  - IdentityService/docker-compose.yml declares postgres and (if used) redis; include ../OTPService/docker-compose.yml for OTP dependency
- Acceptance (Identity):
  - [] 4 projects under IdentityService/\* created and referenced
  - [] DbContext + IRepository<T> + IUnitOfWork implemented
  - [] JWT issuing + refresh rotate + logout implemented
  - [] OTP client calls Send/Verify
  - [] Postgres via env; compose up works
  - [] Swagger reachable; routes casing rules respected

Payment Service - Blueprint and Rules

- Projects: `PaymentService.Api` | `.Application` | `.Domain` | `.Infrastructure`

Port/Adapter Architecture

- Payment Gateway (Bank Integration):
  - Port: `IPaymentGateway` in Domain/Ports — defines `StartAsync` and `VerifyAsync`
  - Factory: `IPaymentGatewayFactory` for resolving gateways by `PaymentProvider` enum
  - Implementations: `PaymentService.Infrastructure/Providers/<GatewayName>PaymentGateway.cs`
- Data Persistence:
  - Port: `IPaymentRepository` in Domain/Ports
  - Implementation: `PaymentRepository` using EF Core + PostgreSQL (`paymentdb`)

Supported Providers
| Provider | Enum Value | Status |
|----------|------------|--------|

Configuration Rules (Sensitive vs Non-Sensitive)

- **appsettings.json** (non-sensitive, committed to git):
  ```json
  {
    "SepGateway": {
      "MerchantName": "NikPlus",
      "WebsiteUrl": "https://nikplusco.com",
      "BaseUrl": "https://sep.shaparak.ir",
      "TokenPath": "/OnlinePG/OnlinePG",
      "VerifyPath": "/verifyTxnRandomSessionkey/ipg/VerifyTransaction",
      "TimeoutSeconds": 30
    }
  }
  ```
- **.env** (secrets, never committed):
  ```
  POSTGRES_HOST=...
  PAYMENT_POSTGRES_DB=paymentdb
  POSTGRES_USER=...
  POSTGRES_PASSWORD=...
  JWT_SECRET=...
  ```
- Options class (`SepGatewayOptions`) binds appsettings first, then overrides secrets from env vars.

Payment Flow

1. **Start:** `POST /v1/api/Payment` → validates amount/provider, creates Payment record, calls gateway `StartAsync`, returns redirect URL
2. **Redirect:** User completes payment at bank gateway
3. **Callback:** Bank POSTs to `POST /v1/api/Payment/Callback/Sep` with transaction result
4. **Verify:** System calls gateway `VerifyAsync`, updates Payment status to Succeeded/Failed

Status Transitions

```
Created → PendingVerification → Succeeded
                             → Failed
                             → Cancelled (by user at gateway)
```

Security Requirements (Mandatory)

- TerminalId and TerminalPassword from environment variables ONLY; never in appsettings.json
- Card numbers masked before logging (format: `123456******7890`)
- Reference numbers masked in logs (format: `AB***CD`)
- No secrets logged at any level
- Amount validation: min 1,000 Rials, max 500,000,000,000 Rials
- Callback endpoint validates `State=OK` and non-empty `RefNum` before processing
- Double-verification prevented (returns existing result if already verified)
- Gateway errors return generic user-facing messages; detailed codes logged only

Endpoints
| Method | Path | Description | Auth |
|--------|------|-------------|------|
| POST | /v1/api/Payment | Start payment | Required |
| POST | /v1/api/Payment/Verify | Verify payment | Required |
| POST | /v1/api/Payment/Callback/Sep | Sep callback | Anonymous |
| POST | /v1/api/Payment/Refund | Refund (501) | Required |
| GET | /v1/api/Payment/{id} | Get by ID | Required |
| GET | /v1/api/Payment/Paged | List payments | Required |
| GET | /v1/api/Me/Payments | My payments | Required |
| GET | /v1/api/Me/Payments/{id} | My payment by ID | Required |

Adding New Payment Gateways

1. Add enum value to `PaymentProvider` (e.g., `Mellat = 2`)
2. Create Options class in Application/Options (e.g., `MellatGatewayOptions`)
3. Create gateway implementation in Infrastructure/Providers (e.g., `MellatPaymentGateway : IPaymentGateway`)
4. Register in `DependencyInjection.AddPaymentInfrastructure()` with HttpClient
5. Add callback endpoint in `PaymentController` (e.g., `POST /v1/api/Payment/Callback/Mellat`)
6. Add env keys for secrets (e.g., `MELLAT_TERMINAL_ID`, `MELLAT_TERMINAL_PASSWORD`)
7. Update AGENTS.md and README.md

Acceptance Checklist (Payment)

- [] Four projects under PaymentService/\* with proper references
- [] `IPaymentGateway` and `IPaymentGatewayFactory` in Domain/Ports
- [] `SepPaymentGateway` implemented with full Start/Verify flow
- [] `PaymentDbContext` with Payment entity; EnsureCreated on startup
- [] FluentValidation for all commands (amount, provider, URLs)
- [] Secrets only in .env; non-sensitive in appsettings.json
- [] No card numbers or passwords in logs
- [] Callback endpoint validates State before processing
- [] Double-verify returns existing result (idempotent)
- [] Swagger reachable; routes casing rules respected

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
