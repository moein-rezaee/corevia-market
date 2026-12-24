[فارسی](./overview.fa.md)

# OTPService Runtime Migration Overview

## Context
- Service: `OTPService`
- Migration owner: OTPService team + Platform Engineering
- Related shared extensions:
	- `ConfigCenterExtension`
	- `SecretStoreExtension`
	- `ConfigLoaderExtension`
	- `Logging`
	- `ErrorHandling`
- Related deployment/runtime environments:
	- Docker Compose production deployment (`OTPService/docker-compose.yml`)
	- GitLab deploy job (`deploy:otp-service`)

## Current State
- Current local runtime files:
	- `OTPService.Api/appsettings.json`: non-sensitive defaults (`Cache`, `Otp`, `Swagger`)
	- real `OTPService.Api/.env`: bootstrap-only provider access (`CONSUL_*`, `VAULT_*`, path/prefix), service version, service URLs
	- `OTPService/docker-compose.yml`: mounts service `.env` and `appsettings.json`
	- `OTPService.Api/Program.cs`: executes `AddConfigLoaderExtension(...)` before options binding
- Current centralized state:
	- Consul config: runtime non-sensitive keys under `nikplus/online-shop/prd/otp-service`
	- Vault secrets: runtime secrets under `nikplus/online-shop/prd/otp-service`
	- Consul service discovery: registration must exist for `otp-service` with `/health`
- Current runtime issues/risks:
	- Missing provider tokens/prefix/path in runtime environment blocks startup
	- Discovery registration drift can route traffic to unhealthy instances

## OTP Send Runtime
- A valid request stores the encrypted code and accepts an `OtpNotificationMessage` in the bounded in-process notification queue.
- The API returns after queue acceptance; it does not wait for the external SMS provider response.
- Four background workers deliver queued messages through `NotificationService`, including the existing best-effort push target.
- Provider failures remain observable in OTPService logs without exposing phone numbers or OTP values to logs.

## Target State
- Non-sensitive config moves to Consul:
	- `Otp:*`, cache provider defaults, and similar non-sensitive runtime values
- Secrets move to Vault:
	- `JWT_SECRET`, `CACHE_ENCRYPTION_KEY`, `REDIS_*` credentials and sensitive connection values
- Service discovery/health metadata moves to Consul:
	- `otp-service` registration + `/health` check
- Local files retained after migration:
	- `appsettings.json` (non-sensitive defaults only)
	- `.env` (bootstrap/provider connectivity and service version only)
- Local files/keys removed after migration:
	- hardcoded local secret values from `.env`

## Scope
- In scope:
	- API startup bootstrap order and DI wiring for ConfigLoader/ConfigCenter/SecretStore
	- runtime env bootstrap keys and deploy-time variable injection
	- runtime migration spec updates (`overview`, `contracts`, `acceptance`, `changelog`)
- Out of scope:
	- changing public OTP API contract payloads
	- replacing current cache or notification integrations

## Key Classification Summary
- Consul keys to create/update:
	- `otp/code-length`
	- `otp/expiry-minutes`
	- `otp/notification-template-key`
	- `cache/default-provider`
	- `swagger/enabled`
	- `swagger/documents/0/name`
	- `swagger/documents/0/title`
	- `swagger/documents/0/version`
	- `swagger/documents/0/description`
	- `swagger/security/enable-bearer`
	- `swagger/ui/enable`
	- `swagger/ui/route-prefix`
	- `swagger/ui/expose-in-production`
	- `swagger/ui/display-request-duration`
	- `swagger/ui/enable-filter`
	- `swagger/ui/default-models-expand-depth`
- Vault secret keys to create/update:
	- `JWT_SECRET`
	- `CACHE_ENCRYPTION_KEY`
	- `REDIS_HOST`
	- `REDIS_PORT`
	- `REDIS_USERNAME`
	- `REDIS_PASSWORD`
- Discovery registrations/checks to create/update:
	- Service name: `otp-service`
	- Health check path: `/health`
	- Service port: `5254`
- Keys scheduled for removal from local files:
	- local hardcoded `JWT_SECRET`
	- local hardcoded `CACHE_ENCRYPTION_KEY`
	- local hardcoded `REDIS_*` credentials

## Risks
- Provider access or policy mismatch: runtime token may not read required Consul/Vault paths
- Bootstrap order issue: moving `AddConfigLoaderExtension(...)` after options binding causes stale values
- Silent fallback risk: missing centralized values can surface late if deployment does not enforce required variables
- Deployment/runtime compatibility risk: CI/CD must inject service-specific runtime provider variables consistently

## Last Updated
- 2026-04-09
