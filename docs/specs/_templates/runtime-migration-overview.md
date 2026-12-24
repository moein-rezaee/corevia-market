[فارسی](./runtime-migration-overview.fa.md)

# Runtime Migration Overview Template


## Context
- Service:
- Migration owner:
- Related shared extensions:
  - `ConfigCenterExtension`
  - `SecretStoreExtension`
  - `ConfigLoaderExtension`
  - `Logging`
  - `ErrorHandling`
- Related deployment/runtime environments:

## Current State
- Current local runtime files:
  - `appsettings.json`:
  - real `.env`:
  - `docker-compose.yml`:
  - `Program.cs`:
- Current centralized state:
  - Consul config:
  - Vault secrets:
  - Consul service discovery:
- Current runtime issues/risks:

## Target State
- Non-sensitive config moves to Consul:
- Secrets move to Vault:
- Service discovery/health metadata moves to Consul:
- Local files retained after migration:
- Local files/keys removed after migration:

## Scope
- In scope:
- Out of scope:

## Key Classification Summary
- Consul keys to create/update:
- Vault secret keys to create/update:
- Discovery registrations/checks to create/update:
- Keys scheduled for removal from local files:

## Risks
- Provider access or policy mismatch:
- Bootstrap order issue:
- Silent fallback risk:
- Deployment/runtime compatibility risk:
