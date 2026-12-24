[فارسی](./contracts.fa.md)

# NotificationService Contracts Spec


## API Base
- `http://<host>:5260/v1/api`

## Core Contract Areas
- Send SMS
- Send push
- Provider-specific status mapping

## Status And Error Contract
- Validation/business input errors: 400
- Unauthorized/forbidden: 401/403
- Not found: 404
- Business conflict: 409
- Not implemented (explicit): 501

## Data Contract Rule
- External contracts must not leak provider/internal identifiers.
- Swagger payload schema must match actual HTTP payload.

## Runtime Configuration Contract
- Service executes `AddConfigLoaderExtension(builder)` before options binding to merge centralized values into IConfiguration.
- Service registers `AddConfigCenterExtension(builder.Configuration)` for non-sensitive centralized config access.
- Service registers `AddSecretStoreExtension(builder.Configuration)` for secret-provider abstraction.
- Consul kebab-case paths are mapped to .NET keys (`section-name/sub-key` -> `SectionName:SubKey`) before binding.
- CI/CD deploy contract uses shared generic provider keys: `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`.
- Notification deploy derives effective prefix/path as `<base>/notification-service` and does not require `NOTIFICATION_*` CI duplicates.
- Push runtime bootstrap is validated through `AddPushNotificationExtensionWithValidation(builder.Configuration)`.
- Required Vault/environment secret keys for push are `VAPID_SUBJECT`, `VAPID_PUBLIC_KEY`, and `VAPID_PRIVATE_KEY`; startup must throw a clear exception when any of them is missing after configuration merge.
- Notification local bootstrap files retain only service bootstrap values (`ASPNETCORE_ENVIRONMENT`, `NOTIFICATION_APP_VERSION`, provider addresses/tokens, and service-specific Consul/Vault prefix/path).
- `PushSubscriptionsDbPath` is a non-sensitive Consul-managed key (`push-subscriptions-db-path`) with an appsettings default and `PUSH_SUBSCRIPTIONS_DB_PATH` environment fallback.
- The NotificationService deploy job creates the writable `data` directory and mounts it at `/data`; central Consul key provisioning is performed by the runtime-provider workflow because the deploy host cannot resolve Docker-only Consul aliases.
- `NotificationService.Api/appsettings.json` must remain valid non-empty JSON and contain the non-sensitive local defaults required for startup (`Jwt`, `Swagger`, SMS template/provider defaults, and push defaults).
- Existing API contracts remain unchanged; this update is internal wiring for runtime configuration sources.

## Last Updated
- 2026-04-22

## SMS-triggered Push
- `POST /v1/api/Notifications/Send` accepts optional `pushUserId` (GUID).
- After SMS success, `NotificationPush:Templates:{templateKey}` is rendered with the SMS parameters and sent to the user's active subscriptions.
- Missing subscriptions, missing push templates, and push provider errors do not fail the SMS request.
- Payment mappings are `PaymentWalletReceiptRegistered` (`206405`) and `PaymentInvoiceRegistered` (`180507`).
- OTP requests may set `pushPhoneNumber`; only subscriptions previously linked to that verified phone through an authenticated request are targeted.
- OTP push payloads include `data.type=otp` and the code so an open login page can autofill and verify without a notification click.
- Subscriptions are stored in the configured durable file path (`PUSH_SUBSCRIPTIONS_DB_PATH`) and require persistent deployment storage.
