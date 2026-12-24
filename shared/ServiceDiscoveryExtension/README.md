# ServiceDiscoveryExtension

English | [فارسی](README.fa.md)

A shared extension that provides service discovery via provider abstraction.

## Purpose
Provide a reusable, provider-based service discovery abstraction for runtime endpoint resolution.

## Scope
- Service endpoint discovery through pluggable providers
- Default provider selection through configuration
- Runtime resolution contracts for consumers

## Prerequisites
- .NET solution with dependency injection setup
- Provider configuration available in appsettings or environment

## Features

- Provider-based service discovery interface
- Default provider resolution through configuration
- Consul provider for runtime endpoint lookup
- Fail-fast behavior for invalid provider or failed provider calls

## Installation

Add project reference:

```xml
<ProjectReference Include="..\ServiceDiscoveryExtension\ServiceDiscoveryExtension.csproj" />
```

## Configuration

```json
{
  "ServiceDiscovery": {
    "DefaultProvider": "Consul",
    "Consul": {
      "Enabled": true,
      "Address": "http://127.0.0.1:8500",
      "Token": "",
      "RequirePassing": true,
      "TimeoutSeconds": 5,
      "BlockedNodeNames": ["server"],
      "RequireNonBlockedNode": true
    }
  }
}
```

When `ServiceDiscovery:Consul:Address` or `ServiceDiscovery:Consul:Token` is not explicitly provisioned, the extension falls back to the shared bootstrap keys `CONSUL_HTTP_ADDR` and `CONSUL_HTTP_TOKEN`.

Service name convention (project standard):
- `nikplus-prd-online-shop-node-port`
- Example: `nikplus-prd-online-shop-sepidar-gateway-5090`

## Run / Usage

```csharp
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);
```

Resolve endpoint:

```csharp
public sealed class MyClient(IServiceDiscoveryService discovery, IConfiguration configuration)
{
    public string GetBaseUrl()
    {
        return discovery.ResolveBaseUrlOrThrow(configuration, "Catalog");
    }
}
```

Important integration rule:
- Do not implement local custom resolver helpers in services.
- Use shared `ResolveBaseUrlOrThrow` to keep discovery-first + fallback behavior consistent.

## Contracts

- Missing provider: throws `InvalidOperationException`
- Provider HTTP failure: throws `InvalidOperationException`
- Unknown service: returns empty result/null

## Validation / Verification
- Build extension project and run tests that consume `IServiceDiscoveryService`.
- Verify provider resolution with at least one healthy service in Consul.

## Troubleshooting
- If provider is not found, verify `ServiceDiscovery:DefaultProvider` matches a registered provider.
- If no endpoint resolves, check provider connectivity and service health registration.

## Change Log
- 2026-04-30: Added node-based filtering with `BlockedNodeNames` and strict `RequireNonBlockedNode` mode for reliability against reserved/server nodes.
- 2026-04-22: Added bootstrap fallback to `CONSUL_HTTP_ADDR` / `CONSUL_HTTP_TOKEN` so services still resolve Consul when explicit `ServiceDiscovery:Consul:*` keys are missing.
- 2026-04-15: Added explicit consumer integration rule to use shared `ResolveBaseUrlOrThrow` and avoid local ad hoc resolvers.
- 2026-04-12: Standardized README sections to documentation governance format.

## Ownership
- Platform Engineering

## Specs

- [Overview](docs/specs/overview.md)
- [Contracts](docs/specs/contracts.md)
- [Acceptance](docs/specs/acceptance.md)
- [Changelog](docs/specs/changelog.md)
