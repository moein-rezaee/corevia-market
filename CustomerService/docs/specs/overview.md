[فارسی](./overview.fa.md)

# CustomerService Runtime Migration Overview

## Context
- Service: `CustomerService`
- Migration owner: CustomerService + Platform Engineering
- Related shared extensions:
	- `ConfigCenterExtension`
	- `SecretStoreExtension`
	- `ConfigLoaderExtension`
	- `Logging`
	- `ErrorHandling`
- Related deployment/runtime environments:
	- Local docker-compose
	- GitLab deploy job for `customer-service`
	- Production runtime on `~/workspace/services/prod/customer-service`

## Current State
- Current local runtime files:
	- `CustomerService.Api/appsettings.json`: non-sensitive defaults for Swagger/HttpClientRest/DataSync/Sepidar/provider mode.
	- `CustomerService.Api/.env`: bootstrap/provider keys with compatibility fallback URLs and service version.
	- `docker-compose.yml`: mounts appsettings/.env and runs `customerservice`.
	- `CustomerService.Api/Program.cs`: `AddConfigLoaderExtension(...)` runs before options binding and before config-dependent registrations.
- Current centralized state:
	- Consul config: service keys expected under `nikplus/online-shop/prd/customer-service`.
	- Vault secrets: service keys expected under `nikplus/online-shop/prd/customer-service`.
	- Consul service discovery: service name `customer-service`, health path `/health`.
- Current runtime issues/risks:
	- Runtime provider readability and canonical discovery evidence must still be validated using real runtime credentials.

## Target State
- Non-sensitive config moves to Consul:
	- `Jwt/*`, `Swagger/*`, `ServiceDiscovery/Services/*`, `Sepidar/*` (non-discovery provider defaults), `HttpClientRest/*`, `DataSync/*`, selected `ServiceProvider/*` and auth policy config.
- Secrets move to Vault:
	- `JWT_SECRET`, `SERVICE_AUTH_CLIENT_SECRET`, database/cache credentials, provider tokens/credentials.
- Service discovery/health metadata is managed operationally in Consul agent/catalog registration, not as app-config keys under service prefix.
- Local files retained after migration:
	- `appsettings.json` with local non-sensitive defaults.
	- `.env` with centralized provider bootstrap keys and app version.
- Local files/keys removed after migration:
	- Direct local secret keys and runtime connection credentials from `.env`.

## Scope
- In scope:
	- Program bootstrap order migration to `ConfigLoaderExtension`.
	- DI registration for ConfigCenter/SecretStore abstractions.
	- `.env` cleanup to bootstrap-only values.
	- GitLab deploy alignment with shared runtime CI variables and per-service suffix derivation.
	- Spec updates for runtime migration flow.
- Out of scope:
	- Actual provisioning of Consul/Vault keys in production.
	- External Consul service registration runtime operation outside repository code.

## Key Classification Summary
- Consul keys to create/update:
	- `service-provider/default-provider`
	- `sepidar/timeout-seconds`
	- `sepidar/cache-ttl/*`
	- `sepidar/division-types/*`
	- `http-client-rest/*`
	- `data-sync/jobs/*`
	- (no discovery metadata keys under app-config prefix)
- Vault secret keys to create/update:
	- `JWT_SECRET`
	- `SERVICE_AUTH_CLIENT_SECRET`
	- `SQLSERVER_HOST`, `SQLSERVER_PORT`, `SQLSERVER_DB`, `SQLSERVER_USER`, `SQLSERVER_PASSWORD`
	- `REDIS_HOST`, `REDIS_PORT`, `REDIS_USERNAME`, `REDIS_PASSWORD`
	- `CACHE_ENCRYPTION_KEY`
- Discovery registrations/checks to create/update:
	- Service: `customer-service`
	- Health endpoint: `/health`
- Keys scheduled for removal from local files:
	- all above secret/credential/runtime endpoint keys from local `.env`.

## Risks
- Provider access or policy mismatch: missing Consul/Vault ACLs may force fallback.
- Bootstrap order issue: config consumers reading values before `AddConfigLoaderExtension(...)`.
- Silent fallback risk: fallback is allowed by shared spec but must remain observable in logs.
- Deployment/runtime compatibility risk: if centralized keys are not provisioned before deploy, runtime behavior may remain on local fallback values.
