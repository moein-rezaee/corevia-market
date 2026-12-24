[فارسی](./README.fa.md)

# ConfigCenterExtension

Metadata:
- Last Updated: 2026-04-07
- Owner: Platform Engineering
- Status: Active
- Version: 1.0.0

## Purpose
Provide a ports-and-adapters extension for non-sensitive runtime configuration.
Current provider is Consul KV, and additional providers can be added later without changing service contracts.

## Scope
- Read single config values by key.
- Read config trees by prefix.
- Provider factory and default-provider routing.

## Prerequisites
- Consul is reachable from runtime.
- ACL token is provided when required.
- Service has DI access to IConfiguration and IHttpClientFactory.

## Configuration
- `ConfigCenter:DefaultProvider` (default: `Consul`)
- `ConfigCenter:Consul:Address` or `CONSUL_HTTP_ADDR`
- `ConfigCenter:Consul:Token` or `CONSUL_HTTP_TOKEN`
- `ConfigCenter:Consul:KeyPrefix`
- `ConfigCenter:Consul:TimeoutSeconds`

Example:

```json
{
  "ConfigCenter": {
    "DefaultProvider": "Consul",
    "Consul": {
      "Address": "http://consul:8500",
      "KeyPrefix": "nikplus/online-shop/prd/notification-service",
      "TimeoutSeconds": 10
    }
  }
}
```

## Run / Usage
Register in `Program.cs`:

```csharp
builder.Services.AddConfigCenterExtension(builder.Configuration);
// or fail-fast
builder.Services.AddConfigCenterExtensionWithValidation(builder.Configuration);
```

Usage in a service:

```csharp
public class SmsSettingsReader
{
    private readonly IConfigCenterService _configCenter;

    public SmsSettingsReader(IConfigCenterService configCenter)
    {
        _configCenter = configCenter;
    }

    public async Task<string?> GetDefaultProviderAsync(CancellationToken ct)
    {
        return await _configCenter.GetValueAsync("sms/default-provider", ct);
    }
}
```

## Validation / Verification
- Build extension project.
- Verify `AddConfigCenterExtensionWithValidation` fails when Consul address is missing.
- Verify reads with KV raw and recurse endpoints.

## Troubleshooting
- `401/403`: ACL token is missing or insufficient.
- `404`: key/prefix not found in Consul KV.
- Timeout: check `CONSUL_HTTP_ADDR`, network, and timeout config.

## Change Log
- 2026-04-07: Initial extension with Consul provider, factory, and service contracts.

## Ownership
- Owner: Platform Engineering
