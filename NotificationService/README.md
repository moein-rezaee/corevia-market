[فارسی](./README.fa.md)

# Notification Service


The Notification Service is responsible for sending SMS messages through Kavenegar/Farapayamak providers using the shared `SmsExtension`.

## Projects

- `NotificationService.Api` – ASP.NET Core Web API
- `NotificationService.Application` – CQRS + MediatR + FluentValidation
- `NotificationService.Domain` – Entities and ports
- `NotificationService.Infrastructure` – Provider implementations

## Configuration

### Appsettings (`NotificationService.Api/appsettings.json`)

| Section | Keys | Purpose |
| --- | --- | --- |
| `Sms` | `DefaultProvider` | Select default provider (`Kavenegar` or `Farapayamak`) |
| `NotificationSms` | `Templates:Otp` | OTP template `bodyId` (for Farapayamak: `93848`) |
| `NotificationSms` | `Templates:PaymentWalletReceiptRegistered` | Wallet top-up receipt template `bodyId` (`206405`) |
| `NotificationSms` | `Templates:PaymentInvoiceRegistered` | Online checkout invoice template `bodyId` (`180507`) |
| `PushNotification` | `DefaultProvider`, `DefaultIcon`, `DefaultBadge`, `DefaultTtl` | Web push defaults |
| `Jwt` | `Issuer`, `Audience` | JWT metadata (non-sensitive) |
| `Swagger` | `Title`, `Description`, `Version` | Swagger metadata |

`NotificationService.Api/appsettings.json` is a required non-sensitive bootstrap file and must stay valid, non-empty JSON in production deployments.

### Environment Variables (`NotificationService.Api/.env`)

| Key | Description |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | Runtime environment (`Production`, `Development`, ...) |
| `NOTIFICATION_APP_VERSION` | Service runtime version shown by root endpoint |
| `CONSUL_HTTP_ADDR` | Consul base address for centralized config reads |
| `CONSUL_HTTP_TOKEN` | Consul ACL token for KV reads (if ACL enabled) |
| `CONFIG_CENTER_PREFIX` | Consul key prefix for NotificationService runtime configuration |
| `VAULT_ADDR` | Vault base address for secret-provider access |
| `VAULT_TOKEN` | Vault token for runtime secret reads |
| `SECRET_STORE_PATH` | Vault secret path used by NotificationService runtime bootstrap |

Secrets such as `JWT_SECRET`, `VAPID_*`, and provider credentials are expected to be loaded from Vault via `ConfigLoaderExtension`.
Web push bootstrap is fail-fast: if `VAPID_SUBJECT`, `VAPID_PUBLIC_KEY`, or `VAPID_PRIVATE_KEY` are missing after configuration merge, startup must stop with a clear exception.

## Endpoints

### Send SMS

| Method | Path | Description | Auth |
|--------|------|-------------|------|
| POST | `/v1/api/Notifications/Send` | Send SMS | Anonymous |

#### Request Body

```json
{
  "PhoneNumber": "09xxxxxxxxx",
  "TemplateKey": "Otp",
  "Parameters": ["12345"]
}
```

#### Success Response

```json
{
  "success": true,
  "provider": "Farapayamak"
}
```

## Running Locally

```bash
cd NotificationService/NotificationService.Api
dotnet restore
dotnet run
```

Or from the service root:

```bash
cd NotificationService
dotnet run --project NotificationService.Api/NotificationService.Api.csproj
```

The service starts on the port defined in `.env`. Swagger UI is available at `http://localhost:5260/swagger/index.html`.

## Docker Compose

```bash
docker compose -f NotificationService/docker-compose.yml up --build
```

Ensure the `online-shop` network exists before running Compose (`docker network create online-shop`).

## Notes

- The default provider is read from `Sms:DefaultProvider` in `appsettings.json`.
- `builder.AddConfigLoaderExtension()` runs before options binding and injects centralized configuration into `IConfiguration`.
- `builder.Services.AddPushNotificationExtensionWithValidation(...)` enforces startup validation for required `VAPID_*` secrets instead of deferring failure to request time.
- Both providers can be configured simultaneously and selected via Factory at runtime.
- For testing, you can enable a Fake provider that logs messages without actually sending them.
- Service-specific runtime migration evidence is tracked in [docs/RUNTIME_MIGRATION_CHECKLIST.md](./docs/RUNTIME_MIGRATION_CHECKLIST.md).

## Default Port

- **5260** (HTTP)


## Purpose
This document provides operational and integration guidance for `NotificationService`.

## Scope
- Service behavior overview
- Configuration and usage guidance
- Validation and troubleshooting references

## Prerequisites
- Required runtime dependencies are installed
- Required environment variables are configured
- Required service access is available

## Run / Usage
- Use the run commands and endpoint examples already documented in this file

## Validation / Verification
- Validate documented flows against the current implementation and `scripts/docs/audit.sh`

## Troubleshooting
- Check service logs, configuration values, and dependency connectivity first

## Change Log
- 2026-04-22: Restored a valid non-empty `appsettings.json` baseline to prevent startup failure during OTP/send-notification flows and synchronized version to `2.0.8`.
- 2026-04-13: Enforced fail-fast startup validation for required `VAPID_*` push secrets, added service runtime-migration checklist evidence, and synchronized version to `2.0.7`.
- 2026-04-08: Added centralized configuration bootstrap extension to load Consul/Vault values into runtime configuration and synchronized version to `2.0.5`.
- 2026-04-07: Integrated `ConfigCenterExtension` (Consul) and `SecretStoreExtension` (Vault) wiring in startup; version synchronized to `2.0.4`.
- 2026-03-29: Standard sections added to align the README with repository documentation governance.

## Ownership
- NotificationService team
