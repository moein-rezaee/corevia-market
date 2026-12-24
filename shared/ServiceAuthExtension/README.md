[فارسی](./README.fa.md)

# ServiceAuthExtension


A shared extension for **acquiring M2M (Machine-to-Machine) tokens** when a service needs to call another authenticated service.

## Relationship with JwtSecurityExtension

These two extensions work together but serve different purposes:

| Extension | Purpose | Direction | Used By |
|-----------|---------|-----------|---------|
| **JwtSecurityExtension** | Validate incoming tokens | Inbound | Services receiving authenticated requests |
| **ServiceAuthExtension** | Acquire tokens for outgoing calls | Outbound | Services calling other authenticated services |

### Visual Flow

```
┌─────────────────┐                      ┌─────────────────┐
│  OrderService   │                      │ CustomerService │
│                 │                      │                 │
│ Uses:           │    HTTP Request      │ Uses:           │
│ ServiceAuth     │  ─────────────────►  │ JwtSecurity     │
│ (get token)     │  + Bearer M2M Token  │ (validate token)│
│                 │                      │                 │
└────────┬────────┘                      └─────────────────┘
         │
         │ POST /token (client_credentials)
         ▼
┌─────────────────┐
│ IdentityService │
│ (issues tokens) │
└─────────────────┘
```

## Purpose

This extension provides:
- Automatic M2M token acquisition from IdentityService
- Token caching with automatic refresh before expiry
- `ServiceAuthHandler` for adding Bearer tokens to outgoing HTTP requests
- Easy integration with `HttpClient` via `AddServiceAuth()` extension method

## Usage

### 1. Add the package reference

```xml
<ItemGroup>
  <ProjectReference Include=".../shared/ServiceAuthExtension/ServiceAuthExtension.csproj" />
</ItemGroup>
```

### 2. Configure in appsettings.json

```json
{
  "ServiceDiscovery": {
    "Services": {
      "Identity": {
        "ServiceName": "nikplus-prd-online-shop-identity-service-5270",
        "ServiceNames": "nikplus-prd-online-shop-identity-service-5270,identity-service",
        "Scheme": "http"
      }
    }
  },
  "ServiceAuth": {
    "TokenEndpoint": "/token",
    "TokenRefreshBufferSeconds": 60,
    "TimeoutSeconds": 30
  }
}
```

### 3. Configure secrets in .env

```bash
# M2M Client credentials (do not put secrets in appsettings.json)
SERVICE_AUTH_CLIENT_ID=order-service
SERVICE_AUTH_CLIENT_SECRET=ord-s3cr3t-k3y-f0r-m2m-auth-2024
```

### 4. Register in Program.cs

```csharp
using ServiceAuthExtension;

// Register ServiceAuth extension
builder.Services.AddServiceAuthExtension(builder.Configuration);
builder.Services.AddServiceEventAuth(); // Optional: bridge ServiceAuth with EventBus auth

// Add auth handler to HttpClients that need M2M authentication
builder.Services.AddHttpClient<ICustomerClient, CustomerHttpClient>()
    .AddServiceAuth();
```

### 5. Use in HTTP clients

With `AddServiceAuth()`, the Bearer token is automatically added to all requests:

```csharp
public class CustomerHttpClient : ICustomerClient
{
    private readonly HttpClient _httpClient;

    public CustomerHttpClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri("http://customer-service:5265");
    }

    public async Task<CustomerDto?> GetByPhoneAsync(string phone, CancellationToken ct)
    {
        // Token is automatically added by ServiceAuthHandler
        var response = await _httpClient.GetAsync($"/v1/api/Customer/ByPhone/{phone}", ct);
        // ...
    }
}
```

## Configuration Reference

| Setting | Env Variable | Description | Default |
|---------|--------------|-------------|---------|
| `ServiceDiscovery:Services:Identity:ServiceName` | - | Primary discovery name for Identity target | (recommended) |
| `ServiceDiscovery:Services:Identity:ServiceNames` | - | Comma-separated fallback discovery names for Identity target | (optional) |
| `ServiceDiscovery:Services:Identity:Scheme` | - | URL scheme for resolved discovery endpoint | `http` |
| `ServiceAuth:IdentityBaseUrl` | `IDENTITY_BASE_URL` | Direct base URL fallback when discovery is not configured | (optional) |
| `ServiceAuth:ClientId` | `SERVICE_AUTH_CLIENT_ID` | M2M client ID | (required) |
| `ServiceAuth:ClientSecret` | `SERVICE_AUTH_CLIENT_SECRET` | M2M client secret | (required) |
| `ServiceAuth:TokenEndpoint` | - | Token endpoint path | `/token` |
| `ServiceAuth:TokenRefreshBufferSeconds` | - | Seconds before expiry to refresh | `60` |
| `ServiceAuth:TimeoutSeconds` | - | HTTP timeout for token requests | `30` |
| `ServiceAuth:EventAuthEnabled` | `EVENT_AUTH_ENABLED` | Enable EventBus token issue/validation bridge | `false` |
| `ServiceAuth:IntrospectionEndpoint` | `EVENT_AUTH_INTROSPECTION_ENDPOINT` | Introspection endpoint path or absolute `http`/`https` URL | `/introspect` |
| `ServiceAuth:EventAuthRequiredScope` | `EVENT_AUTH_REQUIRED_SCOPE` | Required scope for consumed events | `event.publish` |

## Token Flow

1. Service needs to call another authenticated service
2. `ServiceAuthHandler` intercepts the request
3. `IServiceTokenProvider.GetTokenAsync()` is called:
   - If valid token exists in cache → return cached token
   - Otherwise → call IdentityService `/token` with client_credentials grant
   - Cache the new token (expiry minus buffer time)
4. Bearer token is added to the outgoing request
5. Target service validates the token using shared JWT configuration

## Security Notes

- **Never** put client secrets in `appsettings.json` - use environment variables only
- Tokens are cached in-memory with automatic refresh before expiry
- Token acquisition failures are logged (without secrets) and throw exceptions
- Each service should have its own M2M client with minimal required scopes

## M2M Client Registration

M2M clients are seeded in IdentityService. See `IdentityService/IdentityService.Application/Features/Identity/Services/IdentitySeedService.cs` for the seed configuration.

### Current M2M Clients

| Client ID | Purpose | Scopes |
|-----------|---------|--------|
| `identity-service` | IdentityService → OTPService | `otp.send` |
| `otp-service` | OTPService → NotificationService | `notification.send` |
| `order-service` | OrderService → CustomerService, SepidarGateway | `customer.read`, `sepidar.read` |
| `invoice-service` | InvoiceService → CustomerService, SepidarGateway | `customer.read`, `sepidar.read` |
| `catalog-service` | CatalogService → SepidarGateway | `sepidar.read` |
| `customer-service` | CustomerService → SepidarGateway | `sepidar.read`, `sepidar.write` |
| `basket-service` | BasketService → CatalogService, CustomerService | `catalog.read`, `customer.read` |
| `payment-service` | PaymentService → InvoiceService | `invoice.read` |

---


```xml
<ItemGroup>
  <ProjectReference Include=".../shared/ServiceAuthExtension/ServiceAuthExtension.csproj" />
</ItemGroup>
```


```json
{
  "ServiceAuth": {
    "IdentityBaseUrl": "http://identity-service:5270",
    "TokenEndpoint": "/token",
    "TokenRefreshBufferSeconds": 60,
    "TimeoutSeconds": 30
  }
}
```


```bash
SERVICE_AUTH_CLIENT_ID=order-service
SERVICE_AUTH_CLIENT_SECRET=ord-s3cr3t-k3y-f0r-m2m-auth-2024
```


```csharp
using ServiceAuthExtension;

builder.Services.AddServiceAuthExtension(builder.Configuration);

builder.Services.AddHttpClient<ICustomerClient, CustomerHttpClient>()
    .AddServiceAuth();
```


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
- If EventAuth logs `file:///introspect`, configure Identity discovery/base URL or upgrade to the version that resolves `/introspect` against Identity instead of treating it as a local file URL.

## Change Log
- 2026-07-03: Fixed EventAuth introspection endpoint resolution for relative `/introspect` paths on macOS.
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
