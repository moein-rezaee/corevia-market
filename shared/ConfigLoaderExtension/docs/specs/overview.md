[فارسی](./overview.fa.md)

# ConfigLoaderExtension Overview Spec

## Goal
Define a shared runtime bootstrap extension that merges centralized config and secrets into IConfiguration before service option binding.

## Scope
- Load service `.env` bootstrap values before `WebApplicationBuilder` creation, including executable-side values for native packages when the service manager working directory differs.
- Read the service-scoped config tree from ConfigCenterExtension using `CONFIG_CENTER_PREFIX`.
- Read the service-scoped secret map from SecretStoreExtension using `SECRET_STORE_PATH`.
- Convert kebab-case config keys to .NET section key format.
- Preserve standalone appsettings/environment fallback when bootstrap prefix/path values are omitted.
- Seed and consume a service-scoped local provider snapshot through `COREVIA_RUNTIME_CACHE_PATH` for restart/offline recovery.
- Refresh the complete snapshot on a five-minute hosted interval when both providers recover.

## Non-Goals
- Provider-specific API logic (handled by provider extensions).
- Secret rotation workflows.

## Last Updated
- 2026-08-05
