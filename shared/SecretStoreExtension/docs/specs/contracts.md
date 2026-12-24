[فارسی](./contracts.fa.md)

# SecretStoreExtension Contracts Spec

## Public Registration Contracts
- `AddSecretStoreExtension(IConfiguration)`
- `AddSecretStoreExtensionWithValidation(IConfiguration)`

## Port Contracts
- `ISecretStoreService`
  - `GetSecretAsync(path, key)`
  - `GetSecretsAsync(path)`
  - `SetSecretsAsync(path, secrets)`
- `ISecretProviderFactory`
  - `GetDefault()`
  - `Get(providerName)`
  - `GetAll()`
- `ISecretProvider`
  - same CRUD-level methods as provider contract

## Error Contracts
- Validation mode throws clear `InvalidOperationException` when Vault address is missing.
- Missing key/path returns null/empty dictionary as applicable.

## Provider Contract
- Provider names are case-insensitive.
- Repeated registration of a provider name is idempotent; the first registration is retained.
- Initial provider: `Vault`.
- New providers must implement `ISecretProvider` without changing service contracts.
- SecretStore mount configuration supports `VAULT_MOUNT` as the preferred environment/bootstrap key.
- `SecretStore:MountPath` and `SecretStore:Vault:Mount` remain backward-compatible local fallbacks only.
- When `VAULT_MOUNT` exists, it takes precedence over appsettings/config values.

## Last Updated
- 2026-05-02
