[فارسی](./README.fa.md)

# ConfigLoaderExtension

Metadata:
- Last Updated: 2026-08-05
- Owner: Platform Engineering
- Status: Active
- Version: 1.1.6

- Last Updated: 2026-08-28
- Owner: Platform Engineering
- Status: Active
- Version: 1.1.3

## Purpose
Provide a shared bootstrap extension that loads centralized config (Consul) and secrets (Vault) into `IConfiguration` before options binding.

## Scope
- Runtime merge of centralized config values into `.NET` configuration keys.
- Runtime merge of centralized secret values as env-style keys.
- Runtime `.env` loading from the current working directory and then from the published executable base directory for native service installs, without overriding existing process/current-directory values and without importing empty placeholder values.
- Non-breaking fallback to local appsettings/environment variables when providers are unavailable.
- Local provider cache at `COREVIA_RUNTIME_CACHE_PATH` stores the last complete Consul/Vault snapshot for restart and outage recovery.
- A hosted refresh updates that snapshot every five minutes after both providers become available again.

## Key Mapping Rule
- Consul relative key path uses `/` separator and kebab-case segments.
- `ConfigLoaderExtension` maps paths to `.NET` configuration keys as `Section:Nested:Key` with PascalCase segments.
- Numeric path segments are preserved for indexed options binding.
- Example:
    - Consul key: `nikplus/online-shop/prd/notification-service/notification-sms/templates/otp`
    - Relative path: `notification-sms/templates/otp`
    - Final IConfiguration key: `NotificationSms:Templates:Otp`

## Prerequisites
- `ConfigCenterExtension` and `SecretStoreExtension` are registered via project references.
- Runtime env values for provider access are available.

## Configuration
- `CONFIG_CENTER_PREFIX`: Consul prefix for service runtime config.
- `SECRET_STORE_PATH`: Vault secret path for service runtime secrets.
- Both values are required bootstrap keys. `CONFIG_CENTER_PREFIX` is used as the Consul query prefix, and `SECRET_STORE_PATH` must stay relative to the configured Vault mount.
- `COREVIA_RUNTIME_CACHE_PATH` is the service-scoped local cache file. The installer seeds it before service start; runtime bootstrap uses it when Consul or Vault is unavailable and never replaces it with a partial provider response.
- Successfully loaded centralized values have final precedence over local compatibility values. Local `.env`/environment values remain fallback inputs when a centralized key is unavailable.

## Run / Usage
```csharp
RuntimeEnvironmentFileLoader.Load();

builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.AddConfigLoaderExtension();
```

`WebApplicationBuilder` and the generic `HostApplicationBuilder` are both supported. The generic-host overload is used by process transports such as MCP `stdio`, so configuration bootstrap does not require an HTTP server.

## Validation / Verification
- Build target service and verify options still bind.
- Verify centralized keys override local appsettings as expected.
- Verify fallback works when Consul/Vault are unreachable.
- Verify a seeded cache is used during restart with both providers unavailable, then verify the cache timestamp changes after the five-minute refresh interval when both providers recover.

## Troubleshooting
- If centralized values are not applied, verify `CONFIG_CENTER_PREFIX` and `SECRET_STORE_PATH`.
- If bootstrap fails before provider access, verify the service `.env` or process environment contains non-empty `CONFIG_CENTER_PREFIX` and `SECRET_STORE_PATH` values.
- Verify `CONSUL_HTTP_ADDR/CONSUL_HTTP_TOKEN` and `VAULT_ADDR/VAULT_TOKEN`.
- For launchd/systemd/Windows Service installs, ensure the service `.env` is deployed beside the published executable when the service working directory is not the application directory.
- API projects include their service-local `.env` in publish output through the root `Directory.Build.targets`; if a native package is missing Vault bootstrap values, inspect the installed application directory for `.env` first.

## Change Log
- 2026-08-05: v1.1.6 added an atomic service-scoped Consul/Vault cache, startup fallback to the last complete snapshot, and a five-minute background refresh when provider connectivity returns.
- 2026-06-16: v1.1.4 made native package `.env` loading additive so the executable-side `.env` can supply missing bootstrap paths even when the service manager working directory contains another `.env`; empty `.env` placeholders are no longer imported into process environment so they cannot override centralized secrets; added the root publish target that guarantees service `.env` files are copied to publish output.
- 2026-06-18: v1.1.5 made successful Consul/Vault values the final configuration layer so packaged compatibility URLs cannot override centralized runtime values.
- 2026-06-16: v1.1.3 restored service-scoped bootstrap path handling by requiring `CONFIG_CENTER_PREFIX`/`SECRET_STORE_PATH`, querying Consul from the configured prefix, and removing hardcoded service fallback paths.
- 2026-06-13: v1.1.2 added `RuntimeEnvironmentFileLoader` so native service installs can load `.env` from the published executable directory when the process working directory differs.

- 2026-08-28: v1.1.3 added the generic-host overload used by non-HTTP process transports such as MCP `stdio`, while preserving the same bootstrap ordering and merge behavior.
- 2026-06-19: v1.1.2 skips centralized bootstrap when `CONFIG_CENTER_PREFIX` or `SECRET_STORE_PATH` is omitted, preserving standalone appsettings/env fallback and avoiding cross-service default paths.
- 2026-04-09: v1.1.1 added explicit warning logs for Consul/Vault fallback activation.
- 2026-04-08: v1.1.0 added explicit abstraction layer (`IConfigurationBootstrapService`, `IConfigurationKeyMapper`) and moved merge orchestration to `Core/ConfigLoaderService`.
- 2026-04-08: v1.0.0 initial release.

## Ownership
- Owner: Platform Engineering
