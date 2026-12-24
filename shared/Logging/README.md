[فارسی](./README.fa.md)

# Logging


Shared extension for **consistent logging and correlation IDs** across all microservices.

Metadata:
- Last Updated: 2026-08-28
- Owner: Platform Engineering
- Status: Active
- Version: 1.1.1

## Purpose

This extension provides:
- Centralized logging configuration
- Optional service-owned file logging through `COREVIA_LOG_DIR`
- Correlation ID generation and propagation
- Request/response logging with consistent format
- Scope-based logging for traceability

## Usage

### 1. Add package reference

```xml
<ItemGroup>
  <ProjectReference Include=".../shared/Logging/Logging.csproj" />
</ItemGroup>
```

### 2. Register in Program.cs

```csharp
using Logging;

builder.AddLoggingExtension();

// ... after app.Build()

app.UseLoggingExtension(); // Adds correlation ID middleware
```

When a native installer sets `COREVIA_LOG_DIR`, the extension also writes the service's own runtime logs to:

```text
<COREVIA_LOG_DIR>/service.log
```

The file is opened with shared read access so installer/support tools can read it while the service is running.

For process transports that reserve stdout for protocol frames, keep application logs on stderr after registration:

```csharp
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
```
### 3. Use ILogger in your code

```csharp
public class CustomerService
{
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(ILogger<CustomerService> logger)
    {
        _logger = logger;
    }

    public async Task<Customer> GetByIdAsync(Guid id)
    {
        _logger.LogInformation("Fetching customer {CustomerId}", id);
        // ... implementation
    }
}
```

## Correlation ID

Every request gets a unique correlation ID that propagates through logs:

```
[2024-01-15 10:30:45] [Information] [CorrelationId: abc-123] Fetching customer 12345
[2024-01-15 10:30:45] [Information] [CorrelationId: abc-123] Customer found
```

### Accessing Correlation ID

```csharp
using Logging.Abstractions;

public class MyService
{
    private readonly ICorrelationIdAccessor _correlationAccessor;

    public MyService(ICorrelationIdAccessor correlationAccessor)
    {
        _correlationAccessor = correlationAccessor;
    }

    public void DoWork()
    {
        var correlationId = _correlationAccessor.CorrelationId;
        // Use for external API calls, message headers, etc.
    }
}
```

### Propagating to External Services

```csharp
httpClient.DefaultRequestHeaders.Add("X-Correlation-Id", correlationId);
```

## Log Levels

| Level | When to Use |
|-------|-------------|
| `Trace` | Detailed debugging (disabled in production) |
| `Debug` | Development debugging |
| `Information` | Normal operations (request started, completed) |
| `Warning` | Recoverable issues (retry, fallback) |
| `Error` | Failures that need attention |
| `Critical` | System-wide failures |

## Best Practices

- Use structured logging: `_logger.LogInformation("User {UserId} logged in", userId)`
- **Never** log sensitive data (passwords, tokens, PII)
- Include correlation IDs in external service calls
- Use appropriate log levels

## Change Log

- 2026-08-28: v1.1.1 documents stderr-only console logging for protocol transports such as MCP `stdio`.

## Ownership

- Owner: Platform Engineering

---


```csharp
using Logging;

builder.AddLoggingExtension();
app.UseLoggingExtension();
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
- 2026-06-17: v1.0.1 added optional `COREVIA_LOG_DIR` file logging for native service installs.
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
