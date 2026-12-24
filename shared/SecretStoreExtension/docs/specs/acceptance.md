[فارسی](./acceptance.fa.md)

# SecretStoreExtension Acceptance Spec

## Scenario 1: Registration
- Given service startup
- When `AddSecretStoreExtension` is called
- Then all ports/factory registrations are available in DI

## Scenario 2: Validation
- Given missing Vault address
- When `AddSecretStoreExtensionWithValidation` is called
- Then startup fails with a clear message

## Scenario 3: Read Secrets
- Given existing Vault KV v2 path
- When `GetSecretsAsync(path)` is called
- Then dictionary values are returned

## Scenario 3b: Duplicate Registration
- Given the extension is registered more than once during application bootstrap
- When the provider factory is constructed
- Then providers with the same case-insensitive name are coalesced and startup continues

## Scenario 4: Provider Extensibility
- Given additional provider implementation
- When provider is registered
- Then factory can resolve it without changing `ISecretStoreService`

## Last Updated
- 2026-04-07
