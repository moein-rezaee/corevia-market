[فارسی](./SEEDING_TROUBLESHOOTING.fa.md)

# Identity Service Seeding Troubleshooting Guide


- File: `IdentityService/IdentityService.Api/.env`


- File: `IdentityService/IdentityService.Api/Program.cs`


- File: `IdentityService/IdentityService.Infrastructure.Postgres/DbInitializer.cs`


- File: `IdentityService/IdentityService.Application/Features/Identity/Services/IdentitySeedService.cs`


```bash
cd /path/to/OnlineShop
git pull origin feat/add-woccomerce-client-to-identity
```


```bash
```


```bash
docker-compose up -d
```


```bash
docker logs -f identity-service

docker logs identity-service 2>&1 | tail -100
```


```
✅ Database initialization completed successfully!
🌱 Starting complete identity seed process...
✅ Roles seeded successfully
✅ Permissions seeded successfully
✅ Scopes seeded successfully
✅ Clients seeded successfully
✅ Complete identity seed process finished successfully!
```


```
❌ Database initialization failed
Cannot connect to database
Error initializing identity database
```


```bash
curl -X POST "http://localhost:5270/token" \
  -d "grant_type=client_credentials&client_id=woocommerce-service&client_secret=woo-s3cr3t-k3y-f0r-m2m-auth-2024"
```


```json
{
  "access_token": "eyJ0eXAiOiJKV1QiLCJhbGc...",
  "token_type": "Bearer",
  "expires_in": 900
}
```


```json
{
  "error": "invalid_client",
  "error_description": "Client not found or inactive"
}
```


| ----------------------- | ------------------------------------------ |


```bash
docker-compose down -v
docker-compose up -d
```


## Purpose
This document exists to provide actionable, up-to-date guidance for this component.

## Scope
This document covers operational usage, maintenance expectations, and integration boundaries.

## Prerequisites
- Required runtime dependencies are installed.
- Required environment values are configured.
- Required access permissions are available.

## Configuration
- Keep runtime-sensitive values in real/main environment files.
- Keep version values synchronized between project version source and main environment.

## Run / Usage
- Follow the commands and workflows already documented in this file.
- Use repository scripts where available.

## Validation / Verification
- Validate behavior with existing test/health-check commands.
- Validate docs quality with: `scripts/docs/audit.sh`.

## Troubleshooting
- Check service logs and recent config/version changes.
- Re-verify main environment values before rollback decisions.

## Change Log
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
