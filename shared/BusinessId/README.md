[فارسی](./README.fa.md)

# BusinessId


Shared extension for **deterministic GUID generation** from provider IDs (e.g., Sepidar numeric IDs → stable GUIDs).

## Purpose

This extension provides:
- Deterministic GUID generation from provider + entity + ID
- Reversible encoding (GUID → original provider ID)
- Provider-agnostic business IDs for API contracts
- Consistent ID format across all services

## Why BusinessId?

External providers (like Sepidar ERP) use numeric IDs (e.g., `6619`). Our APIs expose GUIDs for:
- Consistent format across all entities
- URL-safe identifiers
- Provider abstraction (switch providers without breaking clients)
- Deterministic: same input always produces same GUID

## Usage

### 1. Add package reference

```xml
<ItemGroup>
  <ProjectReference Include=".../shared/BusinessId/BusinessId.csproj" />
  <ProjectReference Include=".../shared/ProviderPolicy/ProviderPolicy.csproj" />
</ItemGroup>
```

### 2. Register in Program.cs

```csharp
using BusinessIdExtension;
using ProviderPolicyExtension;

builder.Services.AddProviderPolicyExtension(builder.Configuration);
builder.Services.AddBusinessIdExtension(builder.Configuration);
```

### 3. Use IBusinessIdEncoder

```csharp
using BusinessIdExtension.Abstractions;

public class CustomerMapper
{
    private readonly IBusinessIdEncoder _encoder;

    public CustomerMapper(IBusinessIdEncoder encoder)
    {
        _encoder = encoder;
    }

    public CustomerDto Map(SepidarCustomer sepidar)
    {
        // Provider ID (6619) → Business GUID
        var businessId = _encoder.Encode("Customer", sepidar.CustomerID);
        
        return new CustomerDto
        {
            Id = businessId,
            Name = sepidar.CustomerName
        };
    }

    public long GetProviderId(Guid businessId)
    {
        // Business GUID → Provider ID (6619)
        return _encoder.Decode("Customer", businessId);
    }
}
```

## Configuration

Provider name from environment:

```bash
SEPIDAR_PROVIDER_NAME=Sepidar
```

## How It Works

1. Input: Provider name (`Sepidar`) + Entity (`Customer`) + ID (`6619`)
2. Create seed string: `Sepidar:Customer:6619`
3. Hash with SHA256
4. Take first 16 bytes as GUID
5. Result: Deterministic GUID like `a1b2c3d4-e5f6-7890-abcd-ef1234567890`

Same input always produces the same GUID, making it reversible via lookup or recalculation.

## Entities Supported

Per provider policy (see ProviderPolicy extension):
- Customer, CustomerCategory
- Item, Unit, Currency, SaleType, Stock, Price
- Quotation, Invoice
- City, Province, Country
- And more...

---


```csharp
using BusinessIdExtension.Abstractions;

// Provider ID → Business GUID
var businessId = _encoder.Encode("Customer", sepidarCustomerId);

// Business GUID → Provider ID
var providerId = _encoder.Decode("Customer", businessId);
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
