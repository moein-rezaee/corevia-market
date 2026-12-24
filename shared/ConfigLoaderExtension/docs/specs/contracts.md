[فارسی](./contracts.fa.md)

# ConfigLoaderExtension Contracts Spec

## Public Contract
- `AddConfigLoaderExtension(WebApplicationBuilder)`
- `RuntimeEnvironmentFileLoader.Load()`

## Abstraction Contract
- `IConfigurationBootstrapService` handles centralized merge orchestration.
- `IConfigurationKeyMapper` handles path-to-.NET key mapping logic.
- `DependencyInjection` must only wire services and execute bootstrap flow.

## Behavioral Contract
- `RuntimeEnvironmentFileLoader.Load()` loads `.env` from `Directory.GetCurrentDirectory()` first.
- It also loads `.env` from `AppContext.BaseDirectory` when that path differs, so executable-side native package bootstrap values can fill keys that the current working directory did not provide.
- Existing process environment values take precedence over `.env` file values.
- Empty `.env` values are ignored and must not be imported into process environment, so local placeholders such as `SQLSERVER_PASSWORD=` cannot override centralized secrets after bootstrap merge.
- Successfully loaded Consul and Vault values are the final configuration layer and override non-bootstrap compatibility values loaded from local `.env` or process environment.
- Local values remain available only as explicit fallback when the corresponding centralized value is absent because provider loading failed or returned no key.
- API project publish output must include the service-local `.env` so native packages install bootstrap values beside the executable.
- This preserves local development behavior while supporting launchd/systemd/Windows Service installs where the service working directory differs from the published executable directory.
- Uses `CONFIG_CENTER_PREFIX` to select relevant centralized config keys.
- Uses `SECRET_STORE_PATH` (path relative to configured SecretStore mount) to load runtime secrets.
- `CONFIG_CENTER_PREFIX` and `SECRET_STORE_PATH` are required bootstrap values; the extension must not substitute another service's hardcoded prefix/path.
- ConfigCenter is queried with the configured `CONFIG_CENTER_PREFIX`; returned absolute keys are normalized back to paths relative to that prefix before kebab-case mapping.
- Adds merged values to IConfiguration through in-memory collection.
- Keeps fallback behavior if providers are unavailable or bootstrap prefix/path values are intentionally omitted.
- Reads the last complete provider snapshot from `COREVIA_RUNTIME_CACHE_PATH` when either provider is unavailable; a partial provider response must not overwrite that snapshot.
- Registers a hosted refresh loop that attempts a complete Consul/Vault cache replacement every five minutes; refresh failures retain the previous snapshot.
- Fallback mode must be observable via warning/error logs and must not leak secrets.

## Compatibility Contract
- Must stay compatible with `ConfigCenterExtension` and `SecretStoreExtension` APIs.
- Must not require domain/application code changes in consumers.

## Last Updated
- 2026-08-05
