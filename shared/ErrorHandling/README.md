[فارسی](./README.fa.md)

# ErrorHandling


Shared extension for **consistent error responses** across all microservices using ProblemDetails format.

## Purpose

This extension provides:
- Centralized exception handling middleware
- Consistent ProblemDetails JSON responses (RFC 7807)
- Custom exception types for different error scenarios
- Validation error formatting
- No sensitive data leakage in error responses

## Usage

### 1. Add package reference

```xml
<ItemGroup>
  <ProjectReference Include=".../shared/ErrorHandling/ErrorHandling.csproj" />
</ItemGroup>
```

### 2. Register in Program.cs

```csharp
using ErrorHandling;

builder.Services.AddErrorHandling();

// ... after app.Build()

app.UseErrorHandling(); // Must be early in pipeline
```

### 3. Throw exceptions in your code

```csharp
using ErrorHandling.Core.Exceptions;

// 404 Not Found
throw new NotFoundException("Customer not found.");

// 400 Bad Request
throw new BadRequestException("Invalid phone number format.");

// 401 Unauthorized
throw new UnauthorizedException("Token expired.");

// 502 Bad Gateway (external service failure)
throw new ExternalServiceException("Sepidar API timeout.");

// 501 Not Implemented
throw new NotImplementedFeatureException("Payment refund not yet supported.");
```

## Exception Types

| Exception | HTTP Status | When to Use |
|-----------|-------------|-------------|
| `NotFoundException` | 404 | Resource not found |
| `BadRequestException` | 400 | Invalid input/validation failure |
| `UnauthorizedException` | 401 | Authentication failed |
| `ForbiddenException` | 403 | Access denied |
| `ConflictException` | 409 | Resource conflict |
| `ExternalServiceException` | 502 | External API failure |
| `NotImplementedFeatureException` | 501 | Feature not yet implemented |

## Response Format

All errors return ProblemDetails JSON:

```json
{
  "type": "https://httpstatuses.io/404",
  "title": "Not Found",
  "status": 404,
  "detail": "Customer not found.",
  "instance": "/v1/api/Customer/12345",
  "errorCode": "not_found",
  "traceId": "0HMVQ..."
}
```

### Validation Errors

```json
{
  "type": "https://httpstatuses.io/400",
  "title": "Validation failed.",
  "status": 400,
  "detail": "Refer to the errors collection for additional details.",
  "errors": {
    "PhoneNumber": ["Phone number is required.", "Invalid format."]
  },
  "errorCode": "validation_error",
  "traceId": "0HMVQ..."
}
```

## Security Notes

- Exception messages are included in responses - avoid sensitive data
- Stack traces are **never** included in responses
- Detailed errors are logged server-side only

---


```csharp
using ErrorHandling;
using ErrorHandling.Core.Exceptions;

builder.Services.AddErrorHandling();
app.UseErrorHandling();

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
