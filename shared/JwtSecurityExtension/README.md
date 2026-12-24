[فارسی](./README.fa.md)

# JwtSecurityExtension


Shared extension for **validating incoming JWT tokens** in microservices.

## Purpose

This extension configures ASP.NET Core JWT Bearer authentication to validate tokens issued by IdentityService. It's used by any service that needs to **receive and validate** authenticated requests.

**Key Point:** This extension is for **token validation**, not token generation. IdentityService issues tokens; other services use this extension to validate them.

## Relationship with ServiceAuthExtension

| Extension | Purpose | Used When |
|-----------|---------|-----------|
| **JwtSecurityExtension** | Validate incoming tokens | Service receives authenticated requests |
| **ServiceAuthExtension** | Acquire M2M tokens | Service calls other authenticated services |

Example flow:
1. OrderService needs to call CustomerService `/v1/api/Customer/ByPhone`
2. OrderService uses **ServiceAuthExtension** to get M2M token from IdentityService
3. OrderService sends request to CustomerService with Bearer token
4. CustomerService uses **JwtSecurityExtension** to validate the token

## Usage

### 1. Add package reference

```xml
<ItemGroup>
  <ProjectReference Include=".../shared/JwtSecurityExtension/JwtSecurityExtension.csproj" />
</ItemGroup>
```

### 2. Configure in appsettings.json

```json
{
  "Jwt": {
    "Issuer": "IdentityService",
    "Audience": "IdentityClients"
  }
}
```

### 3. Configure secret in .env

```bash
# Must match IdentityService JWT_SECRET
JWT_SECRET=your-secret-key-at-least-16-bytes
```

### 4. Register in Program.cs

```csharp
using JwtSecurityExtension;

builder.Services.AddJwtSecurityExtension(builder.Configuration);

// ... after app.Build()

app.UseAuthentication();
app.UseAuthorization();
```

### 5. Protect endpoints

```csharp
[ApiController]
[Route("v1/api/[controller]")]
public class CustomerController : ControllerBase
{
    [HttpGet("ByPhone/{phone}")]
    [Authorize] // Requires valid JWT (user or M2M)
    public async Task<IActionResult> GetByPhone(string phone) { ... }

    [HttpGet("Public")]
    [AllowAnonymous] // No authentication required
    public IActionResult GetPublic() { ... }
}
```

## Configuration Reference

| Setting | Env Variable | Description | Default |
|---------|--------------|-------------|---------|
| `Jwt:Issuer` | - | Expected token issuer | (required) |
| `Jwt:Audience` | - | Expected token audience | (required) |
| `Jwt:Secret` | `JWT_SECRET` | Signing key (prefer env) | (required) |

## Token Types Supported

This extension validates both token types issued by IdentityService:

### User Tokens (from OTP login)
```json
{
  "sub": "user-guid",
  "phone": "09123456789",
  "role": "Customer",
  "scope": "identity.self customer.self ...",
  "token_type": "user"
}
```

### M2M Tokens (from client_credentials)
```json
{
  "sub": "client-guid",
  "client_id": "order-service",
  "client_name": "Order Service",
  "scope": "customer.read sepidar.read",
  "token_type": "service"
}
```

## Security Notes

- **Never** put JWT_SECRET in appsettings.json - use environment variables only
- All services must use the **same** JWT_SECRET as IdentityService
- Token lifetime and clock skew (1 minute) are enforced
- Role claims are automatically mapped to `role` claim type

---


|--------|-----|-------------|


```csharp
using JwtSecurityExtension;

builder.Services.AddJwtSecurityExtension(builder.Configuration);

app.UseAuthentication();
app.UseAuthorization();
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

## Change Log
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
