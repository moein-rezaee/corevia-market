# IdentityService – Agent Guide (AI-Facing)


---

## 1. Purpose & Scope

- **Purpose:**

  - OTP-based login (Send, Verify).
  - JWT issuing (AccessToken) + RefreshToken storage.
  - Refresh flow (token rotation).
  - Logout (revocation of refresh token).


---

## 2. Global Conventions (Inherited from Root `AGENTS.md`)


- **Namespaces:**
- **Routing:**
- **Validation:**
- **ErrorHandling:**
- **Logging:**
- **Swagger:**
- **Configuration & Secrets:**
- **Docker & Compose:**


---

## 3. IdentityService Project Layout

- `IdentityService/IdentityService.Api`
  - Web API (controllers, Program.cs, appsettings.json, Dockerfile).
- `IdentityService/IdentityService.Application`
- `IdentityService/IdentityService.Domain`
- `IdentityService/IdentityService.Infrastructure`
- `IdentityService/IdentityService.Mcp`
  - Executable sibling adapter for MCP-compatible agents; it is not an HTTP client of `IdentityService.Api`.

## 3.1 MCP Sibling Adapter Rules (Normative)

The generic MCP rules are inherited from the pinned [Corevia MCP Source Standard](https://gitlab.example.invalid/corevia/standards/-/blob/main/docs/specs/mcp/contracts.md) and its [source manifest schema](https://gitlab.example.invalid/corevia/standards/-/blob/main/schemas/mcp/mcp-source-manifest.schema.yaml). The service-level lifecycle starts with `mcp-service.create-or-migrate`, which detects the source state and routes to exactly one governed child Pattern: `mcp-source.create-or-update`, `mcp-source.migrate-or-adopt`, followed by `mcp-contract.validate`. Its generated Skill is derived from the Pattern and must not be edited or maintained separately.

IdentityService must not copy or weaken those generic invariants. The local service profile below is the only Identity-specific override:

- `IdentityService.Mcp` is a sibling adapter to `IdentityService.Api`; both are transport adapters over the same Application/Domain capabilities.
- MCP calls Identity Application use cases/MediatR handlers directly. Controllers, the Identity HTTP API, Gateway/Ocelot routes, EF Core, repositories, SQL, and raw infrastructure providers are forbidden dependencies.
- `IdentityService.Application` and `IdentityService.Domain` remain independent from both API and MCP adapters.
- The current supported deployment profiles are local customer installation (`stdio` preferred, authenticated loopback fallback) and customer server (authenticated HTTPS or equivalent private-network controls). A central Corevia MCP Gateway is optional and deferred.

### Identity authorization profile

Identity MCP uses these service-specific scopes, separate from API scopes:

- `identity.mcp.self.read`
- `identity.mcp.self.write`
- `identity.mcp.admin.read`
- `identity.mcp.admin.write`
- `identity.mcp.security.read`
- `identity.mcp.security.write`

The generic Standard defines the server-created `McpExecutionContext` and the rules for Actor, Subject, Tenant, Mode, Delegation, Approval, Audit, and Redaction. Identity-specific behavior is:

- `self`: the current customer context only; no cross-user or cross-tenant selector;
- `admin`: an internal operator/agent context; User/Tenant/Session subjects are resolved and authorized within the Actor's Tenant;
- `security`: Client, Scope, Permission, and Secret metadata operations; disabled by default in the MVP;
- delegated customer access: a signed, short-lived, audience-bound customer context under the narrowly granted self capability; it never broadens effective permission.

There are two supported Agent audiences:

1. an internal administrative Agent with `identity.mcp.admin.*`, tenant-scoped authorization, exact approval for sensitive writes, and complete redacted audit;
2. an Agent acting on behalf of a Customer with the current customer context, only the granted `identity.mcp.self.*` capability, and a valid signed delegation context where delegation is needed.

### Identity Tool profile

Identity exposes both `atomic` Tools (one bounded Application capability) and `business` Tools (one user/Agent goal coordinating multiple Application use cases). Every Tool uses the Standard metadata contract: `name`, `version`, `kind`, `audience`, `risk`, `approvalRequired`, `requiredScopes`, `status`, and `exposable`.

Examples are `identity_get_self_profile`, `identity_list_self_sessions`, `identity_get_user_access_summary`, and `identity_revoke_user_sessions`. A generic `call_identity_api`, arbitrary endpoint/SQL/repository access, and raw AccessToken, RefreshToken, ClientSecret, OTP, JWT signing material, or database credential output are forbidden.

The canonical Identity profile is [`.corevia/mcp/identity-service.yaml`](../.corevia/mcp/identity-service.yaml). The single service-level entry point is [the Identity MCP create-or-migrate values](../.corevia/operations/identity-service-mcp-create-or-migrate.values.yaml). Its generic contract is checked with [the Identity MCP contract values](../.corevia/operations/identity-service-mcp-contract.values.yaml).

The current runtime baseline is implemented in `IdentityService.Mcp` and covered by [the runtime implementation evidence](docs/specs/mcp-runtime-implementation-evidence.md). When changing MCP code, keep the following rules enforceable in source and tests:

- Use the Application/MediatR handlers directly. Never call an API controller, HTTP endpoint, Gateway/Ocelot route, EF Core, repository, SQL, or raw infrastructure provider from MCP code.
- Resolve `Actor`, `Subject`, `Tenant`, `Mode`, scopes, delegation, approval, and correlation data on the server. Never trust prompt text, arbitrary metadata, or a caller-supplied `subjectId`/`userId`/`tenantId` as authorization.
- Self mode is current-user only (`actor = subject`); Admin mode is authenticated, tenant-scoped, and non-delegated; Delegated mode is signed, short-lived, audience/tool/scope/tenant-bound and anti-replay protected. Effective scopes are an intersection and never an escalation.
- Keep the tool catalog bounded and versioned. Combine Atomic tools near one Application capability with Business tools that coordinate Application handlers; never add a generic API proxy. Security tools remain disabled by default.
- Sensitive writes require exact approval bound to Actor/Tenant/Audience/Tool/version/Action/Resource/time/Nonce. Audit accepted, denied, failed, and cancelled calls with redaction; never return or record raw tokens, Secrets, OTP, signing keys, database credentials, or unredacted sensitive payloads.
- `stdio` is the default and must use the Generic Host with stdout reserved for MCP frames and logs on stderr. HTTP is opt-in, authenticated, Host/Origin guarded, loopback-safe by default, and requires HTTPS or explicit trusted private-network controls for non-loopback binding. Do not publicly forward localhost.

Recommended local verification:

```sh
dotnet build IdentityService/IdentityService.Mcp/IdentityService.Mcp.csproj
dotnet test IdentityService/IdentityService.Mcp.Tests/IdentityService.Mcp.Tests.csproj
```

Keep the bilingual specs, manifest, roadmap evidence, and [runtime evidence](docs/specs/mcp-runtime-implementation-evidence.md) synchronized with every MCP behavior or transport change. Remote CI/MR, customer pilot, publication, and production deployment are separate gates; do not report them as complete from local tests.

### Identity transport and enterprise profile

- Local HTTP is loopback-only (`127.0.0.1`/`::1`), authenticated, Host/Origin-checked where applicable, and never publicly forwarded.
- A cloud-hosted AI reaches local MCP only through a trusted local MCP client/Desktop Connector; it cannot connect directly to an offline listener. Consent, egress policy, and redaction apply when data leaves the device.
- AD/LDAP must never be bound directly by MCP. The future enterprise path is `AD/LDAP -> Keycloak User Federation -> OIDC/OAuth2 -> Identity MCP / optional Corevia MCP Gateway`.


---


### 4.1 Endpoints (Api)


- `POST /v1/api/Identity/Send`
  - Body: `{ "PhoneNumber": "09xxxxxxxxx" }`.
  - Handler: `SendCommandHandler`.

- `POST /v1/api/Identity/Verify`
  - Body: `{ "PhoneNumber": "09xxxxxxxxx", "Code": "12345" }`.
  - Response: `{ "accessToken": "...", "refreshToken": "..." }`.
  - Handler: `VerifyCommandHandler`.

- `POST /v1/api/Identity/Refresh`
  - Body: `{ "RefreshToken": "..." }`.
  - Response: `{ "accessToken": "...", "refreshToken": "..." }`.
  - Handler: `RefreshCommandHandler`.

- `POST /v1/api/Identity/Logout`
  - Body: `{ "RefreshToken": "..." }`.
  - Handler: `LogoutCommandHandler`.

### 4.2 Domain Entities

- `User`
  - Properties:
    - `Guid Id`
    - `string PhoneNumber`
    - `DateTime CreatedAt`
    - `DateTime? UpdatedAt`

- `RefreshToken`
  - Properties:
    - `Guid Id`
    - `Guid UserId`
    - `string Token`
    - `DateTime ExpiresAt`
    - `DateTime CreatedAt`
    - `DateTime? RevokedAt` 


### 4.3 Application Layer – Identity Feature

- **DTOs (`IdentityDtos.cs`):**
  - `SendCodeRequest(string PhoneNumber)`
  - `VerifyCodeRequest(string PhoneNumber, string Code)`
  - `TokenResponse(string AccessToken, string RefreshToken)`
  - `RefreshRequest(string RefreshToken)`
  - `LogoutRequest(string RefreshToken)`

- **Commands:**
  - `SendCommand` / `SendCommandHandler`
  - `VerifyCommand` / `VerifyCommandHandler`
  - `RefreshCommand` / `RefreshCommandHandler`
  - `LogoutCommand` / `LogoutCommandHandler`

- **Services:**
  - `IJwtService`
    - `string GenerateAccessToken(User user, Guid? sessionId, IEnumerable<string> roles, Guid? clientId, IEnumerable<string>? scopes, out string jti)`
    - `string GenerateRefreshToken()`

- **Options:**
  - `JwtOptions`:
    - `Issuer`, `Audience`, `Secret`, `AccessTokenMinutes`, `RefreshTokenDays`.

- **Validators:**
  - `SendCodeRequestValidator`
  - `VerifyCodeRequestValidator`


### 4.4 Infrastructure – Data & OTP Client

- **DbContext – `IdentityDbContext`**
  - `DbSet<User> Users`
  - `DbSet<RefreshToken> RefreshTokens`
  - `OnModelCreating`:
    - User:
      - `CreatedAt` Required.
    - RefreshToken:

- **Repository & UnitOfWork:**
  - `IRepository<T>`
    - `GetByIdAsync`, `FirstOrDefaultAsync`, `AddAsync`, `Query()`.
  - `EfRepository<T>`
    - EF-based implementation.
  - `IUnitOfWork`
    - `Repository<T>()`, `SaveChangesAsync()`.
  - `UnitOfWork`

- **OTP Client:**
  - Interface: `IOtpClient`
    - `SendCodeAsync(string phoneNumber, CancellationToken)`.
    - `VerifyCodeAsync(string phoneNumber, string code, CancellationToken)`.
  - Implementation: `OtpHttpClient`
    - Routes:


### 4.5 Program.cs Wiring (Api)

  - `AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)`.
  - `AddEnvironmentVariables()`.
- Logging/Swagger/ErrorHandling:
  - `builder.AddLoggingExtension();`
  - `builder.Services.AddSwaggerExtension(builder.Configuration, builder.Environment);`
  - `builder.Services.AddErrorHandling();`
- Controllers & MediatR & FluentValidation:
  - `builder.Services.AddControllers();`
  - `builder.Services.AddEndpointsApiExplorer();`
  - `AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AssemblyMarker).Assembly));`
  - `AddValidatorsFromAssemblyContaining<AssemblyMarker>();`
  - `AddFluentValidationAutoValidation();`
- JWT Options:
  - `AddOptions<JwtOptions>().Bind(configuration.GetSection("Jwt"))`.
- Database provider adapter:
  - default provider is Postgres and must continue to preserve the existing migration/seed behavior.
  - SQL Server may be selected through `IdentityDb:Provider` or `DB_PROVIDER` without changing application/domain logic.
  - provider-specific EF Core wiring belongs in infrastructure; handlers/controllers must stay provider-agnostic.
- OTP Client & JWT Service:
  - `AddHttpClient<IOtpClient, OtpHttpClient>();`
  - `AddScoped<IJwtService, JwtService>();`
- CORS:
  - Default policy: `AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()`.
- Pipeline:
  - `UseSwaggerExtension`, `UseLoggingExtension`, `UseErrorHandling`.
  - `UseCors()`, `UseAuthentication()`, `UseAuthorization()`, `MapControllers()`.


---


### 5.1 appsettings.json (IdentityService.Api)

- `Jwt` section:
  - `Jwt:Issuer`
  - `Jwt:Audience`
  - `Jwt:AccessTokenMinutes`
  - `Jwt:RefreshTokenDays`

### 5.2 .env (IdentityService.Api/.env)

  - `POSTGRES_DB=authdb`
  - `POSTGRES_USER=postgres`
  - `POSTGRES_PASSWORD=3VaMFf&9QqN@`
- JWT:
- OTP:

### 5.3 Discovery Consumer Fallback Rule

- For OTP upstream calls, IdentityService should prefer `ServiceDiscovery:Services:Otp` (`ServiceName`/`ServiceNames`/`Scheme`).
- If discovery provider is unavailable or no healthy endpoint is returned, fallback to `OTP_BASE_URL` from environment-loaded `IConfiguration` must keep baseline runtime available.
- OTP BaseAddress is resolved centrally in `IdentityService.Infrastructure/DependencyInjection.cs`; `OtpHttpClient` must not read `OTP_BASE_URL` or override `BaseAddress` again.
- `OTP_HTTP_TIMEOUT_SECONDS` / `IdentityOtp:TimeoutSeconds` bounds Identity -> OTP calls. Keep the default short enough to return a controlled upstream timeout before frontend requests abort.


---

## 6. Docker, Compose, Gateway, README

### 6.1 Dockerfile (IdentityService.Api/Dockerfile)

- Stage build:
  - Base image: `mcr.microsoft.com/dotnet/sdk:9.0`.
- Stage final:
  - Base: `mcr.microsoft.com/dotnet/aspnet:9.0`.
  - `EXPOSE 5270`.
  - `ENV ASPNETCORE_URLS=http://+:5270`.
  - `ENTRYPOINT ["dotnet", "IdentityService.Api.dll"]`.

### 6.2 docker-compose.yml (IdentityService/docker-compose.yml)

  - `image: identity-service:0.0.1`.
  - `container_name: identity-service`.
  - `env_file`:
    - `../corevia-legacy/prod/postgres/.env`
    - `./IdentityService.Api/.env`
  - `environment`:
  - `ports`:
  - `volumes`:
    - `./IdentityService.Api/appsettings.json:/app/appsettings.json:ro`
    - `./IdentityService.Api/.env:/app/.env:ro`
  - `depends_on`:
    - `postgres` (healthy)
    - `otpservice` (started)
  - `networks`:
    - `online-shop` (external).

### 6.3 Gateway Route (ocelot.identity.json)

- Route:
  - Downstream: `/v1/api/Identity/{everything}` → `identity-service:5270`.
  - Upstream: `/v1/api/Identity/{everything}`.
  - Methods: `[GET, POST, PUT, DELETE, PATCH]`.
  - `SwaggerKey: IdentityService`.

### 6.4 README (IdentityService/README.md)

  - Docker Compose: `docker compose -f IdentityService/docker-compose.yml up --build`.


---


### 7.1 Entity Model (Domain-Level)


- `User`
    - `Id : Guid` (business id)
    - `CreatedAt : DateTime`
    - `UpdatedAt : DateTime?`
    - `IsActive : bool`

- `UserProfile`
    - `FirstName : string?`
    - `LastName : string?`
    - `Email : string?`
    - `AvatarUrl : string?`
    - `CreatedAt : DateTime`
    - `UpdatedAt : DateTime?`

  - `Id : Guid`
  - `UserId : Guid`
  - `Token : string`
  - `ExpiresAt : DateTime`
  - `CreatedAt : DateTime`
  - `RevokedAt : DateTime?`
  - `ClientId : Guid?`
  - `JwtId : string?`
  - `RevokedReason : string?`
  - `UserSessionId : Guid?`

    - `Id : Guid`
    - `DisplayName : string`
    - `Description : string?`
    - `CreatedAt, UpdatedAt`

    - `Id : Guid`
    - `DisplayName : string`
    - `Description : string?`
    - `IsDeprecated : bool`
    - `DeprecationReason : string?`
    - `CreatedAt, UpdatedAt`

  - `RoleId : Guid`
  - `PermissionId : Guid`

  - `UserId : Guid`
  - `RoleId : Guid`

    - `Id : Guid`
    - `DisplayName : string`
    - `Description : string?`
    - `CreatedAt, UpdatedAt`

  - `ScopeId : Guid`
  - `PermissionId : Guid`

    - `Id : Guid`
    - `ClientId : string` (public id)
    - `Name : string`
    - `Description : string?`
    - `IsActive : bool`
    - `CreatedAt, UpdatedAt`

  - `Id : Guid`
  - `ClientId : Guid`
  - `CreatedAt : DateTime`
  - `ExpiresAt : DateTime?`
  - `RevokedAt : DateTime?`

  - `ClientId : Guid`
  - `ScopeId : Guid`

    - `Id : Guid`
    - `UserId : Guid`
    - `CreatedAt : DateTime`
    - `EndedAt : DateTime?`
    - `DeviceInfo : string?`
    - `IpAddress : string?`
    - `IsRevoked : bool`

    - `Id : Guid`
    - `Name : string`
    - `DisplayName : string`
    - `IsActive : bool`
    - `ExternalId : string?`
    - `CreatedAt, UpdatedAt`

  - `UserId : Guid`
  - `TenantId : Guid`
  - `IsDefault : bool`


### 7.2 Controllers & Endpoints (Blueprint)


   - `POST /v1/api/Identity/Send`
   - `POST /v1/api/Identity/Verify`
   - `POST /v1/api/Identity/Refresh`
   - `POST /v1/api/Identity/Logout`

   - `GET /v1/api/Profile`
   - `PUT /v1/api/Profile`

3. **UsersController**
   - `GET /v1/api/Users` (paged)
     - Query params: `pageNumber`, `pageSize`, `phone?`, `tenantId?`, `roleId?`.
   - `GET /v1/api/Users/{id}`
   - `POST /v1/api/Users`
   - `PUT /v1/api/Users/{id}`
   - `DELETE /v1/api/Users/{id}`

   - `GET /v1/api/Roles` (paged)

5. **PermissionsController**
   - `GET /v1/api/Permissions` (paged)
   - `GET /v1/api/Permissions/{id}`
   - `DELETE /v1/api/Permissions/{id}` (soft-delete: `IsDeprecated=true`)

6. **ScopesController**
   - `GET /v1/api/Scopes` (paged)
   - `POST /v1/api/Scopes`
   - `PUT /v1/api/Scopes/{id}`
   - `DELETE /v1/api/Scopes/{id}`

7. **ClientsController**
   - `GET /v1/api/Clients` (paged)
   - `DELETE /v1/api/Clients/{id}/Secrets/{secretId}` (revoke)

8. **SessionsController**

9. **TenantsController**
   - `GET /v1/api/Tenants` (paged)
   - `GET /v1/api/Tenants/{id}`
   - `POST /v1/api/Tenants`
   - `PUT /v1/api/Tenants/{id}`
   - `DELETE /v1/api/Tenants/{id}`

    - `GET /v1/api/Users/{id}/Tenants`
    - `DELETE /v1/api/Users/{id}/Tenants/{tenantId}`

11. **UserRolesController**
    - `GET /v1/api/Users/{id}/Roles`
    - `DELETE /v1/api/Users/{id}/Roles/{roleId}`

12. **RolePermissionsController**
    - `GET /v1/api/Roles/{id}/Permissions`
    - `DELETE /v1/api/Roles/{id}/Permissions/{permissionId}`

13. **ScopePermissionsController**
    - `GET /v1/api/Scopes/{id}/Permissions`
    - `DELETE /v1/api/Scopes/{id}/Permissions/{permissionId}`

14. **ClientScopesController**
    - `GET /v1/api/Clients/{id}/Scopes`
    - `DELETE /v1/api/Clients/{id}/Scopes/{scopeId}`


- Query parameters:
  - `pageNumber`
  - `pageSize`
    - `TotalCount`
    - `PageNumber`
    - `PageSize`


### 7.4 Nested DTO & Expansion Rules (GET)


  - `GET /Users/{id}`:
    - `Id`
    - `PhoneNumber`
    - `CreatedAt`, `UpdatedAt`
  - `GET /Roles/{id}`:
    - `Id`, `Name`, `DisplayName`, `Description`
  - `GET /Scopes/{id}`:
    - `Id`, `Name`, `DisplayName`
    - `Permissions: PermissionDto[]`
  - `GET /Clients/{id}`:
    - `Id`, `ClientId`, `Name`, `Description`, `IsActive`
    - `Scopes: ScopeDto[]`


  - `UserProfileResponse`:
    - `Id : Guid`
    - `PhoneNumber : string`
    - `CreatedAt : DateTime`
    - `UpdatedAt : DateTime?`
  - `UpdateProfileRequest`:


- **Endpoints:**
  - `GET /v1/api/Profile`
    - Handler: `GetProfileQueryHandler`.
  - `PUT /v1/api/Profile`
    - Handler: `UpdateProfileCommandHandler`.
      - `SaveChangesAsync`.

- **Validation:**


### 7.2 Roles, Permissions, Scopes, Clients, Sessions, Tenants (High-level)

- **Roles & Permissions:**
- **Scopes:**
- **Clients:**
- **Sessions:**
- **Tenants:**


---


---


---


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
