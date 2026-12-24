[فارسی](./changelog.fa.md)

# ConfigLoaderExtension Changelog

## 1.1.6 - 2026-08-05
- Added an atomic service-scoped Consul/Vault provider cache for installer-seeded restart/offline recovery.
- Added startup fallback to the last complete snapshot and a five-minute hosted refresh that replaces the snapshot only after both providers succeed.

## 1.1.5 - 2026-06-18
- Stopped re-applying environment variables after the centralized merge.
- Successful Consul/Vault values now override local compatibility fallbacks, while local values remain available when centralized loading fails or omits a key.

## 1.1.4 - 2026-06-16
- Made `RuntimeEnvironmentFileLoader` load both current-directory and executable-side `.env` files without overriding existing process/current values.
- Ignored empty `.env` placeholder values so installed package placeholders do not override centralized Vault secrets during the final environment merge.
- Added the root `Directory.Build.targets` publish rule so service `.env` files are copied into native package publish output.

## 1.1.3 - 2026-06-16
- Restored service-scoped bootstrap path handling for native package installs.
- `CONFIG_CENTER_PREFIX` and `SECRET_STORE_PATH` are now required bootstrap values and no longer fall back to a hardcoded service path.
- ConfigCenter is queried with the configured service prefix, and returned absolute keys are normalized before .NET key mapping.

## 1.1.2 - 2026-06-13
- Added `RuntimeEnvironmentFileLoader` to load `.env` from the published executable directory when the current working directory does not contain `.env`.
- Updated API services to use the shared runtime environment loader before `WebApplicationBuilder` creation.
- Added root publish target so API service `.env` files are copied into native package publish output.

## 1.1.1 - 2026-04-09
- Added explicit warning logs for Consul/Vault fallback activation in `ConfigLoaderService`.
- Clarified fallback observability requirement in acceptance/contracts specs.

## 1.1.0 - 2026-04-08
- Added abstraction layer with `IConfigurationBootstrapService` and `IConfigurationKeyMapper`.
- Moved merge orchestration from `DependencyInjection` into `Core/ConfigLoaderService`.

## 1.0.0 - 2026-04-08
- Initial release.
- Added shared runtime bootstrap extension for centralized config/secrets merge.
- Added key mapping from kebab-case paths to .NET section keys.
