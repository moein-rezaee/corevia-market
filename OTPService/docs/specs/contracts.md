[فارسی](./contracts.fa.md)

# OTPService Runtime Migration Contracts

## Local Audit Contract
- `appsettings.json` reviewed: Yes (`AllowedHosts`, `Cache`, `Otp`, `Swagger` only)
- real `.env` reviewed: Yes (bootstrap/runtime keys audited)
- `docker-compose.yml` reviewed: Yes (env file and mounted runtime artifacts validated)
- `Program.cs` reviewed: Yes (bootstrap order aligned)
- option classes reviewed: Yes (`OtpOptions`)
- unused/duplicate local keys removed: Yes (local hardcoded secrets removed from `.env`)

## Classification Contract
- Consul-managed config keys:
	- `otp/code-length`
	- `otp/expiry-minutes`
	- `otp/notification-template-key`
	- `cache/default-provider`
	- `swagger/enabled`
	- `swagger/documents/0/{name,title,version,description}`
	- `swagger/security/enable-bearer`
	- `swagger/ui/{enable,route-prefix,expose-in-production,display-request-duration,enable-filter,default-models-expand-depth}`
- Vault-managed secret keys:
	- `JWT_SECRET`
	- `CACHE_ENCRYPTION_KEY`
	- `REDIS_HOST`
	- `REDIS_PORT`
	- `REDIS_USERNAME`
	- `REDIS_PASSWORD`
- Consul-managed discovery items:
	- service registration: `otp-service`
	- service health path: `/health`
	- service port metadata: `5254`
	- consumer discovery config for Notification dependency:
		- `service-discovery/services/notification/service-name`
		- `service-discovery/services/notification/service-names`
		- `service-discovery/services/notification/scheme`
- local bootstrap-only keys retained:
	- `CONSUL_HTTP_ADDR`
	- `CONSUL_HTTP_TOKEN`
	- `CONFIG_CENTER_PREFIX`
	- `VAULT_ADDR`
	- `VAULT_TOKEN`
	- `SECRET_STORE_PATH`
	- `OTP_APP_VERSION`
	- `NOTIFICATION_BASE_URL`

## Discovery Consumer Fallback Contract
- OTPService resolves Notification dependency endpoint primarily from `ServiceDiscovery:Services:Notification`.
- If discovery provider is unavailable or no healthy endpoint is found, service must fallback to `NOTIFICATION_BASE_URL` from environment-loaded `IConfiguration`.
- Discovery failure must be observable via warning logs and must not crash baseline startup when fallback key exists.

## OTP Push Contract
- OTP continues to be sent by SMS for every valid request.
- The OTP notification request also passes `pushPhoneNumber`; NotificationService may send a best-effort push only to subscriptions previously linked to that verified phone.
- Push absence or failure must not change the OTP SMS response or reveal whether the phone has an account.
- OTP send requests are rate-limited per normalized phone number for 60 seconds with error code `otp_rate_limited`.

## Notification Dispatch Contract
- `POST /v1/api/Otp/Send` stores the encrypted OTP and returns once the notification has been accepted by the bounded in-process queue.
- The notification queue has a capacity of 256 messages and four background workers. The request path never waits for Farapayamak/provider latency.
- Queue acceptance means dispatch was accepted; it does not claim that the handset has already received the SMS.
- A full or closed queue returns `503` with error code `otp_notification_queue_unavailable` and removes the newly created code/cooldown so the caller can retry.
- Provider failures are logged by the background worker without leaking phone numbers or OTP values. Queued messages are in-memory and are not recovered across a process restart.

## Naming Contract
- Consul prefix:
	- `nikplus/online-shop/prd/otp-service`
- Consul relative key examples:
	- `otp/code-length`
	- `otp/expiry-minutes`
	- `cache/default-provider`
- Vault secret path:
	- `nikplus/online-shop/prd/otp-service`
- Vault secret key examples:
	- `JWT_SECRET`
	- `CACHE_ENCRYPTION_KEY`
	- `REDIS_PASSWORD`
- Discovery service name / health path:
	- `otp-service` / `/health`
- Discovery service ID / check ID:
	- `nikplus-prd-online-shop-otp-service-5254`
	- `service:nikplus-prd-online-shop-otp-service-5254`

## Execution Order Contract
- Local cleanup is completed before centralized provisioning:
	- Yes. Local hardcoded secrets were removed from `.env` before centralized writes.
- Consul config, Vault secrets, and discovery registration are created/updated before any CI/CD change:
	- Yes. OTP centralized state has been provisioned in Consul/Vault/discovery.
- Provider readability and discovery health are verified before CI/CD change:
	- Yes. Consul/Vault reads and discovery check status were verified on runtime environment.
- CI/CD edits are blocked until centralized provisioning and readability/health checks pass:
	- Required and enforced by governance/checklist.
- CI variable contract for provider bootstrap:
	- Shared generic keys are used: `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`.
	- Service-specific keys (`OTP_*`) are removed from CI contract.
	- Deploy job derives effective prefix/path as `<base>/otp-service`.

## Bootstrap Order Contract
- Base configuration sources are added before `AddConfigLoaderExtension(...)`: Yes (`appsettings.json` + environment variables)
- `AddConfigLoaderExtension(...)` executes before options binding: Yes
- `AddConfigLoaderExtension(...)` executes before config-dependent service registration: Yes
- Services/extensions that depend on centralized values:
	- `AddJwtSecurityExtension(...)`
	- `AddCacheExtension(...)`
	- `Configure<OtpOptions>(...)`
	- `NotificationHttpClient` base URL resolution

## Failure Handling Contract
- Missing required config behavior:
	- startup fails if required runtime values are unresolved in dependent extensions
- Missing required secret behavior:
	- startup fails in JWT extension if `JWT_SECRET` is unavailable
- `401/403` provider access behavior:
	- deployment/runtime tokens must be corrected; migration is not accepted without readable paths
- Invalid path/mount/prefix behavior:
	- bootstrap path/prefix must be fixed in runtime env (`CONFIG_CENTER_PREFIX` / `SECRET_STORE_PATH`)
- Discovery registration failure behavior:
	- deployment is not accepted until Consul registration and `/health` check are healthy
- Shared logging/error-handling paths used:
	- `Logging` and `ErrorHandling` are wired in API pipeline

## Verification Contract
- Provider readability verified with runtime credentials/tokens: required in deploy pipeline via mandatory OTP-specific CI variables
- Injected keys verified in `IConfiguration`: verified through startup order and extension registrations
- Discovery registration verified in Consul: required operational gate for migration completion
- Discovery consumer keys verified in Consul:
	- `service-discovery/services/notification/service-name = nikplus-prd-online-shop-notification-service-5260`
	- `service-discovery/services/notification/service-names = nikplus-prd-online-shop-notification-service-5260,notification-service`
	- `service-discovery/services/notification/scheme = http`
- Smoke-tested endpoint(s):
	- `/health`
	- `GET /swagger/index.html` (depends on centralized `Swagger:*` keys)
	- `POST /v1/api/Otp/Send` (depends on cache + notification base URL; requires an approved safe recipient to avoid unintended SMS delivery)

## Last Updated
- 2026-04-13
