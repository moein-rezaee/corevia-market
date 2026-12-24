[فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# Runtime Migration Checklist

## Purpose
Provide one repeatable operational checklist for migrating a service to centralized runtime configuration through Consul, Vault, `ConfigLoaderExtension`, and Consul service discovery.

## Scope
- Service runtime config migration
- Secret migration
- Discovery registration migration
- Final local file cleanup and runtime verification

## Prerequisites
- Access to the target service code and deployment files
- Access to Consul, Vault, and deployment/runtime environment
- Ability to verify runtime tokens/credentials and smoke test the service

## Configuration
- Identify the service-specific Consul prefix
- Identify the service-specific Vault secret path
- Identify required discovery service name and health endpoint
- Identify local runtime files that must be audited:
  - `appsettings.json`
  - real `.env`
  - `docker-compose.yml`
  - `Program.cs`
  - option classes

## Run / Usage
1. Audit local runtime files and list every active key.
2. Remove unused, dead, and duplicate local keys.
3. Classify each remaining value:
   - non-sensitive config -> Consul
   - secret -> Vault
   - discovery/health metadata -> Consul
   - discovery consumer settings (`ServiceDiscovery:Services:*`) -> Consul app-config under the service prefix
4. Apply naming contracts:
   - Consul path: slash-separated kebab-case under service prefix
   - Vault secret keys: `UPPER_CASE` with single underscores
5. Create or update Consul config keys.
6. Create or update Vault secret keys.
7. Create or update service discovery registration and health metadata in Consul.
   - enforce canonical registration identifiers:
     - `ServiceID` must follow `<company>-<env>-<project>-<service>-<port>`
     - HTTP health `CheckID` must be exactly `service:<ServiceID>`
     - HTTP health `Check.Name` must follow `<service-name>-health`
   - reject duplicate registrations for the same `ServiceName` (old/non-canonical `ServiceID`s must be deregistered)
8. Create or update `ServiceDiscovery:Services:<Dependency>` consumer keys in Consul for every upstream dependency that resolves through discovery.
9. Refactor service consumers to use shared discovery resolve helper (`ResolveBaseUrlOrThrow`) and remove local custom resolver helpers.
10. Ensure all non-sensitive keys in `appsettings.json` are synchronized to Consul, including operational/UI subtrees such as `Swagger`.
11. Ensure Vault keys are synchronized against the full service runtime env inventory (all runtime keys read from env/Vault), excluding provider/bootstrap transport keys (`CONSUL_*`, `VAULT_*`, `CONFIG_CENTER_PREFIX`, `SECRET_STORE_PATH`), service version keys, and discovery-managed `*_BASE_URL` keys for dependencies that are configured under `ServiceDiscovery:Services`.
12. Verify provider readability and discovery health with real runtime tokens/credentials.
13. Do not change CI/CD pipeline, deploy scripts, or environment-injection jobs before steps 5-12 succeed.
14. Verify `Program.cs` calls `AddConfigLoaderExtension(...)` before options binding and before config-dependent registrations.
15. Verify merged values are available in `IConfiguration`.
16. Ensure failures are explicit, human-readable, logged through shared `Logging`, and shaped through shared `ErrorHandling` where applicable.
17. Run at least one real smoke test against a config/secret-dependent endpoint.
18. Perform final cleanup of local `appsettings.json` and `.env`.
19. Update specs/docs/versioning artifacts required by project governance.

## Validation / Verification
- Consul config keys are readable by the runtime token/credential
- Vault secrets are readable by the runtime token/credential
- Discovery registration exists and health endpoint is healthy
- Discovery registration identifiers are canonical (`ServiceID`) and `CheckID=service:<ServiceID>`
- Discovery check display title is canonical (`Check.Name=<service-name>-health`)
- No duplicate registration remains for the same `ServiceName`
- Discovery consumer keys under `ServiceDiscovery:Services:*` are readable from the service Consul prefix
- `Swagger` config subtree is present/readable in Consul when service appsettings contains `Swagger`
- Vault key set matches the full runtime env secret inventory for the service (excluding provider/bootstrap transport keys and discovery-managed dependency `*_BASE_URL` keys)
- No local ad hoc discovery resolver helper remains in the service codebase (`ResolveBaseUrlOrThrow` is used in consumers)
- `IConfiguration` contains the centralized values needed by the service
- No silent failure remains in bootstrap/runtime path
- Smoke-tested endpoint succeeds in the target environment

## Troubleshooting
- `401/403` from Consul/Vault:
  - verify runtime token/policy, not just key existence
- Missing values in `IConfiguration`:
  - verify `AddConfigLoaderExtension(...)` order and provider readability
- Service starts but behavior still uses stale local values:
  - re-check duplicate keys and final local file cleanup
- Discovery mismatch:
  - verify Consul registration name, port, and health path
  - verify canonical `ServiceID` and derived `CheckID=service:<ServiceID>`
  - verify canonical `Check.Name=<service-name>-health`
  - remove stale/non-canonical duplicate registrations for the same service name
  - verify `ServiceDiscovery:Services:<Dependency>` keys exist in Consul and match the actual target service naming contract
  - remove local resolver helper methods and switch consumer wiring to shared `ResolveBaseUrlOrThrow`

## Change Log
- 2026-04-18: Added explicit mandatory checks for complete non-sensitive appsettings sync to Consul (including `Swagger`) and full runtime env secret inventory sync to Vault, with explicit exclusion of discovery-managed dependency `*_BASE_URL` keys.
- 2026-04-15: Added explicit mandatory check to use shared discovery resolver helper (`ResolveBaseUrlOrThrow`) and remove local custom resolver methods.
- 2026-04-14: Added mandatory canonical naming/duplicate-cleanup checks for Consul `ServiceID` and `CheckID`.
- 2026-04-13: Added an explicit checklist step for provisioning discovery consumer config (`ServiceDiscovery:Services:*`) in Consul app-config.
- 2026-04-09: Added explicit sequencing gate: centralized Consul/Vault/discovery provisioning must be completed and verified before any CI/CD changes.
- 2026-04-09: Initial checklist for centralized runtime migration workflow.

## Ownership
- Owner: Platform Engineering
- Reviewers: Service owners, DevOps, Platform Engineering

## Metadata
- Last Updated: 2026-04-18
- Status: Active
- Version: 1.4.0
