[فارسی](./runtime-migration-contracts.fa.md)

# Runtime Migration Contracts Template


## Local Audit Contract
- `appsettings.json` reviewed:
- real `.env` reviewed:
- `docker-compose.yml` reviewed:
- `Program.cs` reviewed:
- option classes reviewed:
- unused/duplicate local keys removed:

## Classification Contract
- Consul-managed config keys:
- Vault-managed secret keys:
- Consul-managed discovery items:
- Consul-managed discovery consumer keys (`ServiceDiscovery:Services:*`):
- local bootstrap-only keys retained:

## Naming Contract
- Consul prefix:
- Consul relative key examples:
- Consul discovery consumer key examples:
  - `service-discovery/services/<dependency>/service-name`
  - `service-discovery/services/<dependency>/service-names`
  - `service-discovery/services/<dependency>/scheme`
- Vault secret path:
- Vault secret key examples:
- Discovery service name / health path:

## Execution Order Contract
- Local cleanup is completed before centralized provisioning:
- Consul config, Vault secrets, and discovery registration are created/updated before any CI/CD change:
- Discovery consumer keys are created/updated in Consul before any CI/CD change:
- Provider readability and discovery health are verified before CI/CD change:
- CI/CD edits are blocked until centralized provisioning and readability/health checks pass:
- CI variables for provider bootstrap use shared generic keys (`CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`) without per-service duplicates:
- Service-specific Consul/Vault prefix/path is derived in deploy job from shared base path plus service suffix:

## Bootstrap Order Contract
- Base configuration sources are added before `AddConfigLoaderExtension(...)`:
- `AddConfigLoaderExtension(...)` executes before options binding:
- `AddConfigLoaderExtension(...)` executes before config-dependent service registration:
- Services/extensions that depend on centralized values:

## Failure Handling Contract
- Missing required config behavior:
- Missing required secret behavior:
- `401/403` provider access behavior:
- Invalid path/mount/prefix behavior:
- Discovery registration failure behavior:
- Shared logging/error-handling paths used:

## Verification Contract
- Provider readability verified with runtime credentials/tokens:
- Injected keys verified in `IConfiguration`:
- Discovery registration verified in Consul:
- Discovery consumer keys verified in Consul:
- Smoke-tested endpoint(s):

<!-- CHANGE_GOVERNANCE_SPEC_2026_02_17 -->
## Change Governance Requirements

- Version bump evaluation is required for every change.
- If runtime/deployment behavior changes, update main environment version keys and project version metadata when applicable.
- Spec and implementation must be updated together when contracts/behavior/validation/error handling change.
- Implementation quality must preserve:
  - Clean Code
  - Clean Architecture boundaries
  - CQRS + Vertical Slice compatibility
