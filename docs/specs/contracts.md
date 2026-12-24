[فارسی](./contracts.fa.md)

# Monorepo Contracts Spec

## SQL Server authentication

- All Market SQL consumers use one connection-string contract.
- A complete `SQLSERVER_USER` and `SQLSERVER_PASSWORD` pair uses SQL Login. A password without a user preserves the legacy `sa` default.
- When both values are absent, Windows Integrated Security is used.
- Named instances accept `server/Sepidar` or `server\Sepidar`, normalize to backslash, and do not append `SQLSERVER_PORT`.
- Sepidar provider and CDC connections default `SQLSERVER_DB` to `Sepidar01`.

## Global HTTP Conventions
- Base API prefix: `v1/api`
- JSON payloads and deterministic error shapes
- Standard status code semantics: 200/201/204, 400, 401, 403, 404, 409, 422, 500, 501

## Version Contract
- Service runtime version is resolved from service-specific env version keys.
- Example/main environment files are not substitutes for real environment version keys.
- Project file version metadata must align with release/version governance.
- When service code changes, the owning service version sources must be updated together (`*.csproj` and the real service `.env` version key).
- When shared extension code changes, the owning extension `*.csproj` version must be updated in the same change.

## Cross-Service Compatibility
- Gateway routes must stay aligned with downstream contracts.
- Frontend API mapping must stay aligned with gateway/downstream contracts.
- Shared bot integrations must expose abstraction-first contracts (client interface + factory + provider) so provider replacement does not break consumers.

## Production Logging Contract
- Every backend service Compose definition must set `logging.driver=json-file`, `logging.options.max-size=20m`, and `logging.options.max-file=5`.
- Production filters must suppress framework request chatter below Warning without suppressing application Information events.
- Full downstream curl reconstruction must not execute at Information level; any Debug representation must mask authorization credentials.

## CI Governance Contract
- GitLab `merge_request_event` pipelines must be enabled for merge validation; a push-only pipeline is not a valid substitute for merge gating.
- The repository-root pipeline governs only the OnlineShop monorepo source. `infrastructure/` and `../corevia-nikplus-ui/` are independent source repositories and must keep their own CI/CD workflows.
- Merge-request pipelines run governance-only stages and must not execute service build/deploy jobs.
- Direct pushes to `develop` run the same pre-build governance gate before any build/deploy stage.
- A pre-build governance gate must execute before any build/deploy stage and fail the pipeline when required version bumps, docs updates, or specs updates are missing.
- Repository-level CI/workflow changes must update global specs and project version metadata in the same change.
- CI job and service images must use the canonical private Nexus registry endpoint (`nexus.example.invalid:8083`). The retired `192.0.2.2:8082`, `198.51.100.155:8082`, and `18882` compatibility paths are prohibited.
- NotificationService CI/CD must create and mount persistent push storage; the derived customer/environment Consul key is provisioned by the runtime-provider workflow, with no customer-specific path hardcoded in deploy scripts.
- Direct pushes to `develop` must create a valid pipeline while documentation publication remains outside this repository.
- Direct pushes to `develop` must run source documentation governance checks without starting a publication job.
- Direct pushes to `develop` that change repository-level GitLab workflow files may re-trigger impacted service build jobs so fresh deployable images can still be produced after CI-rule fixes.
- Root Docusaurus validation/deployment jobs must remain absent from CI until the temporary suspension is explicitly reverted in the pipeline and specs.
- Root docs source files, Docusaurus config, and `docs-site` artifacts must not be removed during the suspension.
- Backend Docker image references must use Docker-compatible registry names without URL schemes. Pull and push defaults use the canonical Nexus Docker registry at `nexus.example.invalid:8083`; `http://nexus.example.invalid:8081` is reserved for Nexus UI/API and NuGet HTTP endpoints. The historical customer Nexus at `198.51.100.155` (any port) is retired and unreachable.
- Backend Dockerfiles must expose `NUGET_SOURCE` as a build argument and apply it to the shared `NuGet.config` before `dotnet restore`.
- Root CI restore uses `http://192.0.2.2:8081/repository/nuget-group/index.json` — the platform host's own private IP, not the public `nexus.example.invalid` hostname, because the CI job runs on the same host as the Nexus container and the public hostname forces an unnecessary hairpin NAT round-trip back to that same machine (see `docs/specs/changelog.md` 0.6.43). Local (non-CI) build defaults, which cannot reach `192.0.2.2`, restore through the public Nexus NuGet endpoint: `http://nexus.example.invalid:8081/repository/nuget-group/index.json`.
- Backend Dockerfiles must keep restore cache boundaries stable by copying only solution/global metadata and project files before `dotnet restore`; full service/shared source trees are copied only after restore.
- Backend Dockerfiles and compose build args must use the common `DOCKER_REGISTRY` base-image argument with the Nexus Docker registry default `nexus.example.invalid:8083`.
- Local repository builds must honor `global.json` and use the pinned .NET 9 SDK family to stay aligned with Docker SDK images.

- Documentation publication jobs are not part of this repository's CI contract.
- Root Markdown documentation source files must not be removed by application or workflow changes.

## Runtime Config/Secret/Discovery Contract
- Services must use centralized runtime bootstrap through `AddConfigLoaderExtension(...)` before options binding.
- Non-sensitive centralized config is sourced from Consul through `ConfigCenterExtension`.
- Secrets are sourced from Vault through `SecretStoreExtension`.
- Discovery base-url resolution in service consumers must use shared `ServiceDiscoveryExtension` helpers (`ResolveBaseUrlOrThrow`) instead of local custom resolver helpers.
- Implementing ad hoc resolver methods (for example local `ResolveServiceBaseUrl(...)`) in service code is non-compliant.
- Secret keys must use UPPER_CASE with single underscores (e.g., `JWT_SECRET`, `VAULT_TOKEN`, `VAPID_PUBLIC_KEY`).
- Consul key naming uses slash-separated kebab-case and must map to PascalCase `IConfiguration` section keys.
- SecretStore provider selection may be defined under `SecretStore` configuration keys (PascalCase), with this baseline:
  - `SecretStore:DefaultProvider=Vault`
- Vault mount is not service app-config. It must not be stored in service `appsettings.json` or Consul app-config.
- Runtime bootstrap secrets access values must be environment-provided:
  - `VAULT_MOUNT` (KV v2 mount, e.g. `nikplus/online-shop`)
  - `SECRET_STORE_PATH` (service-scoped path relative to mount, e.g. `prd/identity-service`)
  - `VAULT_ADDR`
  - `VAULT_TOKEN`
- Runtime config provider access values must be environment-provided:
  - `CONFIG_CENTER_PREFIX` using `<company>/<project>/<environment>/<service>` (e.g. `nikplus/online-shop/prd/identity-service`)
  - `CONSUL_HTTP_ADDR`
  - `CONSUL_HTTP_TOKEN`
- `SECRET_STORE_PATH` must not repeat the mount segment; mount and path are separate contracts.
- `.env` must stay synchronized with live Vault bootstrap/secret availability, and `appsettings.json` non-sensitive config must stay synchronized with live Consul app-config.
- `secret-store/vault/mount` under a service Consul prefix is forbidden because it creates bootstrap drift between Consul and Vault.
- Every service repository must keep a runtime provider manifest and run the Corevia Standards runtime-provider validator per service before build/deploy.
- Service discovery registration must be maintained in Consul with a healthy service endpoint per running instance.
- Consul discovery naming contract:
  - `Service.Name` remains the stable logical dependency name used by consumers (for example `notification-service`).
  - `Service.ID` must use the standardized format `nikplus-prd-online-shop-<service-name>-<port>`.
  - HTTP health `CheckID` must remain the Consul-derived form `service:<Service.ID>`; custom ad hoc `CheckID` formats are not allowed.
- Centralized runtime migration contract:
  - audit local runtime files before migration,
  - remove unused or duplicate local keys,
  - migrate non-sensitive config to Consul, secrets to Vault, and service discovery metadata to Consul,
  - verify provider readability with real runtime credentials/tokens,
  - verify `ConfigLoaderExtension` injects the merged values into `IConfiguration`,
  - review and correct local `appsettings.json` and `.env` after migration.
- Bootstrap order contract:
  - `AddConfigLoaderExtension(...)` must run after base configuration sources are added and before any options binding or service registration that consumes centralized values.
- Failure-handling contract:
  - centralized provider/bootstrap failures must not be swallowed silently,
  - missing required keys, provider authorization failures, invalid path/mount/prefix, and discovery synchronization failures must raise explicit, human-readable, non-sensitive errors,
  - shared `Logging` and `ErrorHandling` patterns must be used for diagnostics and response shaping where applicable.

## Last Updated
- 2026-05-25

- 2026-08-05
