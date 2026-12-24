[فارسی](./README.fa.md)

# SecretStoreExtension

Metadata:
- Last Updated: 2026-04-07
- Owner: Platform Engineering
- Status: Active
- Version: 1.0.0

## Purpose
Provide a ports-and-adapters extension for secrets management in services.
Current provider is Vault, and new providers can be added without changing service-facing contracts.

## Scope
- Secret read/write abstraction for application services.
- Provider factory and default-provider routing.
- Vault adapter implementation.

## Prerequisites
- Vault is reachable from runtime.
- Runtime token is available through secure environment variable.
- Service has DI access to IConfiguration and IHttpClientFactory.

## Configuration
- `SecretStore:DefaultProvider` (default: `Vault`)
- `VAULT_MOUNT` (preferred bootstrap key for Vault KV v2 mount)
- `SecretStore:Vault:Address` or `VAULT_ADDR`
- `SecretStore:MountPath` / `SecretStore:Vault:Mount` (backward-compatible local fallback, default: `kv`)
- `SecretStore:Vault:TokenEnvVar` (default: `VAULT_TOKEN`)
- `SecretStore:Vault:TimeoutSeconds`

Example:

```json
{
  "SecretStore": {
    "DefaultProvider": "Vault",
    "Vault": {
      "Address": "http://vault:8200",
      "TokenEnvVar": "VAULT_TOKEN",
      "TimeoutSeconds": 10
    }
  }
}
```

## Run / Usage
Register in `Program.cs`:

```csharp
builder.Services.AddSecretStoreExtension(builder.Configuration);
// or fail-fast
builder.Services.AddSecretStoreExtensionWithValidation(builder.Configuration);
```

Usage in a service:

```csharp
public class TokenIssuer
{
    private readonly ISecretStoreService _secretStore;

    public TokenIssuer(ISecretStoreService secretStore)
    {
        _secretStore = secretStore;
    }

    public async Task<string?> GetJwtSecretAsync(CancellationToken ct)
    {
        return await _secretStore.GetSecretAsync(
            "prd/notification-service",
            "JWT_SECRET",
            ct);
    }
}
```

## Validation / Verification
- Build extension project.
- Verify `AddSecretStoreExtensionWithValidation` fails when Vault address is missing.
- Verify round-trip with Vault KV v2 API in integration tests.

## Troubleshooting
- `401/403`: runtime token is missing or lacks policy.
- `404`: secret path does not exist in mount.
- Timeout: check `VAULT_ADDR`, network, and timeout config.

## Change Log
- 2026-04-07: Initial extension with Vault provider, factory, and service contracts.

## Ownership
- Owner: Platform Engineering
