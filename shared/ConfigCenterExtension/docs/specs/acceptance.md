[فارسی](./acceptance.fa.md)

# ConfigCenterExtension Acceptance Spec

## Scenario 1: Registration
- Given service startup
- When `AddConfigCenterExtension` is called
- Then all required registrations are available in DI

## Scenario 2: Validation
- Given missing Consul address
- When `AddConfigCenterExtensionWithValidation` is called
- Then startup fails with a clear message

## Scenario 3: Read Single Key
- Given existing key in Consul KV
- When `GetValueAsync(key)` is called
- Then value is returned as text

## Scenario 3b: Duplicate Registration
- Given the extension is registered more than once during application bootstrap
- When the provider factory is constructed
- Then providers with the same case-insensitive name are coalesced and startup continues

## Scenario 4: Read By Prefix
- Given existing keys under a prefix
- When `GetByPrefixAsync(prefix)` is called
- Then decoded key/value map is returned

## Last Updated
- 2026-04-07
