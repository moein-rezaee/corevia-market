[فارسی](./contracts.fa.md)

# ConfigCenterExtension Contracts Spec

## Public Registration Contracts
- `AddConfigCenterExtension(IConfiguration)`
- `AddConfigCenterExtensionWithValidation(IConfiguration)`

## Port Contracts
- `IConfigCenterService`
  - `GetValueAsync(key)`
  - `GetByPrefixAsync(prefix)`
- `IConfigProviderFactory`
  - `GetDefault()`
  - `Get(providerName)`
  - `GetAll()`
- `IConfigProvider`
  - same key/prefix methods

## Error Contracts
- Validation mode throws clear `InvalidOperationException` when Consul address is missing.
- Missing key/prefix returns null/empty dictionary as applicable.

## Provider Contract
- Provider names are case-insensitive.
- Repeated registration of a provider name is idempotent; the first registration is retained.
- Initial provider: `Consul`.
- New providers must implement `IConfigProvider` without changing service contracts.

## Last Updated
- 2026-04-07
