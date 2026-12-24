[فارسی](./README.fa.md)

# OTP Service


The OTP Service is responsible for generating, storing, and validating one-time passwords (OTPs), and sending them via `NotificationService`.

## Projects

- `OTPService.Api` – ASP.NET Core Web API
- `OTPService.Application` – CQRS + MediatR + FluentValidation
- `OTPService.Domain` – Entities and ports
- `OTPService.Infrastructure` – Cache and HTTP Client implementations

## Configuration

### Appsettings (`OTPService.Api/appsettings.json`)

| Section | Keys | Purpose |
| --- | --- | --- |
| `Cache` | `DefaultProvider` | Select cache provider (`Redis` or `Memory`, default: Redis) |
| `Otp` | `CodeLength`, `ExpiryMinutes`, `NotificationTemplateKey` | OTP code length (default: 5), expiry time (default: 2 minutes), and notification template key (default: `Otp`) |
| `Swagger` | `Title`, `Description`, `Version` | Swagger metadata |

### Environment Variables (`OTPService.Api/.env`)

| Key | Description |
| --- | --- |
| `CONSUL_HTTP_ADDR` | Consul address used by `ConfigCenterExtension` |
| `CONSUL_HTTP_TOKEN` | Runtime token for Consul reads |
| `CONFIG_CENTER_PREFIX` | Service-specific Consul prefix (default: `nikplus/online-shop/prd/otp-service`) |
| `VAULT_ADDR` | Vault address used by `SecretStoreExtension` |
| `VAULT_TOKEN` | Runtime token for Vault reads |
| `SECRET_STORE_PATH` | Service-specific Vault secret path (default: `nikplus/online-shop/prd/otp-service`) |
| `ASPNETCORE_URLS` | Host/port binding for the API (default `http://+:5254`) |
| `NOTIFICATION_BASE_URL` | NotificationService address |
| `OTP_APP_VERSION` | Service runtime version key |

Notification upstream endpoint resolution contract:
- primary source: `ServiceDiscovery:Services:Notification` (`ServiceName`/`ServiceNames`/`Scheme`)
- compatibility fallback: `NOTIFICATION_BASE_URL` from environment-loaded `IConfiguration` when discovery is unavailable or no healthy endpoint is returned

### Runtime Migration Notes

- `Program.cs` now executes `AddConfigLoaderExtension(...)` before options binding and config-dependent registrations.
- `ConfigCenterExtension` is registered for non-sensitive centralized runtime values.
- `SecretStoreExtension` is registered for secret-provider abstraction.
- `Swagger:*` runtime keys are centralized in Consul; local `appsettings.json` keeps fallback defaults.
- Local hardcoded runtime secrets were removed from `.env`; secrets are expected from Vault at runtime.
- Consul discovery registration must keep `otp-service` healthy on `/health` with canonical `Service.ID = nikplus-prd-online-shop-otp-service-5254`.

## Endpoints

### Send OTP

| Method | Path | Description | Auth |
|--------|------|-------------|------|
| POST | `/v1/api/Otp/Send` | Generate and queue OTP notification | Anonymous |

#### Request Body

```json
{
  "PhoneNumber": "09xxxxxxxxx"
}
```

#### Success Response

`200 OK` with an empty body. The response confirms that the OTP was stored and accepted for background notification dispatch; it does not wait for handset delivery.

### Verify OTP

| Method | Path | Description | Auth |
|--------|------|-------------|------|
| POST | `/v1/api/Otp/Verify` | Validate OTP code | Anonymous |

#### Request Body

```json
{
  "PhoneNumber": "09xxxxxxxxx",
  "Code": "12345"
}
```

#### Success Response

```json
{
  "valid": true
}
```

## Running Locally

```bash
cd OTPService/OTPService.Api
dotnet restore
dotnet run
```

Or from the service root:

```bash
cd OTPService
dotnet run --project OTPService.Api/OTPService.Api.csproj
```

The service starts on the port defined in `.env`. Swagger UI is available at `http://localhost:5254/swagger/index.html`.

## Docker Compose

```bash
docker compose -f ../corevia-legacy/prod/redis/docker-compose.yml -f OTPService/docker-compose.yml up --build
```

Ensure the `online-shop` network exists before running Compose (`docker network create online-shop`).

## Notes

- OTPService uses `ICacheService.SetEncryptedAsync` to store codes and `GetDecryptedAsync` to retrieve them.
- HTTPS is enabled only when `https` is present in `ASPNETCORE_URLS` so Swagger works in Docker (HTTP-only).
- To send SMS, you need NotificationService running or `NOTIFICATION_BASE_URL` pointing to a valid instance.
- OTP codes are stored encrypted in Redis and deleted after successful validation.
- Deploy pipeline enforces OTP-specific Consul/Vault variables before `docker compose up`.
- `OTP_DISCOVERY_*` environment variables were removed because discovery registration metadata is operational Consul state, not service app configuration.

## Default Port

- **5254** (HTTP)


## Purpose
This document provides operational and integration guidance for `OTPService`.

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
- 2026-04-13: Removed dead local discovery env keys, added explicit `ServiceDiscoveryExtension` project reference, synchronized next local version to `2.0.5`, and verified real Consul/Vault/discovery state for deployed runtime `2.0.4`.
- 2026-04-09: Migrated runtime documentation to Consul/Vault/ConfigLoader + discovery contract.
- 2026-03-29: Standard sections added to align the README with repository documentation governance.

## Ownership
- OTPService team
