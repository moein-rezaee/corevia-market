[فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# NotificationService Runtime Migration Checklist

## Purpose
Track NotificationService runtime migration work against the repository runtime checklist and record what was verified locally versus what remains blocked on real runtime access.

## Scope
- NotificationService local runtime audit
- NotificationService centralized config/secret/discovery classification
- NotificationService startup bootstrap and fail-fast validation review
- NotificationService migration verification status

## Prerequisites
- Access to NotificationService source, compose, env, and spec files
- Access to the real Consul, Vault, and Consul discovery environments for final operational verification

## Configuration
- Service: `NotificationService`
- Local runtime files audited:
  - `NotificationService/NotificationService.Api/appsettings.json`
  - `NotificationService/NotificationService.Api/.env`
  - `NotificationService/docker-compose.yml`
  - `NotificationService/NotificationService.Api/Program.cs`
  - `NotificationService.Application/Features/Notifications/Options/NotificationSmsOptions.cs`
- Consul prefix: `nikplus/online-shop/prd/notification-service`
- Vault secret path: `nikplus/online-shop/prd/notification-service`
- Health endpoint: `/health`

## Run / Usage
1. Use this checklist together with [docs/RUNTIME_MIGRATION_CHECKLIST.md](.../docs/RUNTIME_MIGRATION_CHECKLIST.md).
2. Re-run the local audit whenever NotificationService runtime keys, provider registrations, or deployment wiring change.
3. Complete the blocked items only from a runtime environment that can read Consul, Vault, and discovery with real credentials.

## Validation / Verification
- `appsettings.json` local defaults reviewed:
  - `Sms:DefaultProvider`, `NotificationSms:Templates:Otp`, `PushNotification:*`, `Jwt:*`, and `Swagger:*` remain non-sensitive defaults or metadata.
- `.env` reviewed:
  - retains bootstrap-only values: `ASPNETCORE_ENVIRONMENT`, `NOTIFICATION_APP_VERSION`, `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`.
- `docker-compose.yml` reviewed:
  - mounts only `appsettings.json` and `.env`, exposes port `5260`, and uses `/health` for container health checks.
- `Program.cs` reviewed:
  - adds base config sources, calls `AddConfigLoaderExtension()` before option binding, then registers JWT/SMS/push services.
  - uses `AddPushNotificationExtensionWithValidation(...)` so missing push secrets fail at startup.
- Options reviewed:
  - `NotificationSmsOptions` binds only to `NotificationSms`.
- Runtime key classification:
  - Consul-managed config keys:
    - `sms/default-provider`
    - `notification-sms/templates/otp`
    - `push-notification/default-provider`
    - `push-notification/default-icon`
    - `push-notification/default-badge`
    - `push-notification/default-ttl`
    - `jwt/issuer`
    - `jwt/audience`
    - `swagger/*`
  - Vault-managed secret keys:
    - `JWT_SECRET`
    - `VAPID_SUBJECT`
    - `VAPID_PUBLIC_KEY`
    - `VAPID_PRIVATE_KEY`
    - `FARAPAYAMAK_USERNAME`
    - `FARAPAYAMAK_PASSWORD`
    - `FARAPAYAMAK_FROM`
    - `KAVENEGAR_API_KEY`
    - `KAVENEGAR_SENDER`
  - Consul discovery operational items:
    - service registration for `notification-service`
    - health check path `/health`
    - standardized `Service.ID`: `nikplus-prd-online-shop-notification-service-5260`
    - derived `CheckID`: `service:nikplus-prd-online-shop-notification-service-5260`
- Evidence status:
  - Local code/config audit: complete
  - Local bootstrap/fail-fast wiring update: complete
  - Consul key readability with real runtime token: complete on 2026-04-13 UTC
  - Vault secret readability with real runtime token: complete on 2026-04-13 UTC
  - Discovery registration and `passing` health verification: complete on 2026-04-13 UTC
  - Real config/secret-dependent smoke test against deployed runtime: complete on 2026-04-13 UTC
- Runtime evidence captured from server `198.51.100.155` on 2026-04-13 UTC:
  - deployed NotificationService runtime version: `2.0.5`
  - `curl http://localhost:5260/health` from inside the container returned healthy status
  - `curl http://localhost:5260/` from inside the container reported version `2.0.5`
  - Consul KV read with runtime token returned NotificationService keys under `nikplus/online-shop/prd/notification-service`
  - Verified raw Consul values:
    - `notification-sms/templates/otp` = `93848`
    - `sms/default-provider` = `farapayamak`
  - Vault KV v2 read with runtime token returned `200` from `kv/data/nikplus/online-shop/prd/notification-service`
  - Consul discovery query `v1/health/service/notification-service?passing=true` returned `passing`
  - Operational cleanup applied on 2026-04-13 UTC:
    - removed `service/http-port` from the service Consul config prefix
    - removed `service/version` from the service Consul config prefix
    - updated Consul service registration tag from `version:2.0.4` to `version:2.0.5`
  - Discovery naming normalization applied on 2026-04-13 UTC:
    - previous `Service.ID`: `notification-service-prd-1`
    - current `Service.ID`: `nikplus-prd-online-shop-notification-service-5260`
    - current `CheckID`: `service:nikplus-prd-online-shop-notification-service-5260`

## Troubleshooting
- If startup fails on push bootstrap, verify `VAPID_SUBJECT`, `VAPID_PUBLIC_KEY`, and `VAPID_PRIVATE_KEY` are present at the merged configuration layer.
- If centralized values do not appear in `IConfiguration`, verify `CONFIG_CENTER_PREFIX`, `SECRET_STORE_PATH`, provider tokens, and the order of `AddConfigLoaderExtension()`.
- If runtime verification remains blocked, do not mark the migration complete; capture the missing access and keep the checklist status explicit.
- If future deployment changes the runtime version, re-verify Consul registration tags and root endpoint version together.

## Change Log
- 2026-04-13: Initial NotificationService-specific checklist with local audit evidence, runtime key classification, and explicit blocked status for external provider verification.
- 2026-04-13: Replaced blocked provider verification with real server evidence from `198.51.100.155`, removed operational metadata keys from the Consul config prefix, and synchronized Consul discovery version tags with the deployed runtime version `2.0.5`.
- 2026-04-13: Normalized NotificationService Consul discovery naming to the canonical `Service.ID` / `CheckID` contract.

## Ownership
- Owner: NotificationService team
- Reviewers: Platform Engineering, DevOps

## Status Summary
- Migration implementation status: complete
- Final operational migration status: complete for the deployed `2.0.5` runtime on 2026-04-13 UTC
