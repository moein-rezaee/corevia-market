[فارسی](./changelog.fa.md)

# Gateway Spec Changelog

## 0.4.7 (2026-09-09)
- Removed the legacy Vault mount from appsettings; runtime provider paths remain environment-owned.
- Bumped Gateway runtime version metadata to `1.0.27`.

## 0.4.6 (2026-09-06)
- Added an explicit two-minute Ocelot timeout to the product route so slow catalog reads do not fail at the gateway's implicit 90-second limit.
- Bumped Gateway release version to `1.0.26` in both the API project file and runtime `.env` key.

## 0.4.5 (2026-07-06)
- Allowed authenticated `PUT /v1/api/Me/Customer` through the customer Ocelot route so profile edits reach CustomerService instead of failing at the gateway.
- Bumped Gateway release version to `1.0.23` in both the API project file and runtime `.env` key.

## 0.4.4 (2026-07-06)
- Published the authenticated `/v1/api/Me/ProfileStatus` customer route through Ocelot so profile status refreshes no longer return gateway 404.
- Bumped Gateway release version to `1.0.22` in both the API project file and runtime `.env` key.

## 0.4.3 (2026-04-14)
- Synchronized local service version sources to `1.0.17` (`Gateway.Api.csproj` and `Gateway.Api/.env`).
- Verified real runtime provider readability on server for `nikplus/online-shop/prd/gateway`:
  - Consul KV read succeeded with runtime token.
  - Vault secret read returned `200`.
- Re-registered canonical gateway discovery entry in Consul and verified passing health:
  - `ServiceID=nikplus-prd-online-shop-gateway-5280`
  - `CheckID=service:nikplus-prd-online-shop-gateway-5280`

## 0.4.2 (2026-04-12)
- Added API startup wiring for `ServiceDiscoveryExtension` so gateway service registration/health lifecycle is managed through the shared discovery extension.
- Kept centralized bootstrap order (`ConfigLoaderExtension` before config-dependent registrations) unchanged.

## 0.4.1 (2026-04-10)
- Hardened gateway startup so malformed centralized `SwaggerEndPoints` no longer crashes process startup.
- Added graceful degradation: when `SwaggerForOcelot` UI initialization fails, gateway continues serving proxy routes and logs an explicit error.
- Closed spec gap by defining mandatory array-based Consul schema for `SwaggerEndPoints` and explicitly forbidding named-object key shapes.

## 0.4.0 (2026-04-09)
- Migrated Gateway runtime bootstrap to centralized providers (`ConfigLoaderExtension`, `ConfigCenterExtension`, `SecretStoreExtension`).
- Added shared six-key CI bootstrap provider injection in deploy workflow with service suffix derivation (`.../gateway`).
- Centralized non-sensitive JWT/Swagger/SwaggerEndPoints config in Consul and centralized `JWT_SECRET` in Vault.
- Added fallback-observable bootstrap behavior via shared ConfigLoader warning logs.
- Added Consul discovery registration contract for `gateway` with `/health`.


## 0.3.0 (2026-02-17)
- Replaced generic baseline with service-logic aware spec content.
- Added explicit responsibility/dependency/negative-scenario contract notes.

## 0.2.0 (2026-02-17)
- Completed service-level baseline specs (`overview`, `contracts`, `acceptance`).

## 0.1.0
- Initial service-level spec baseline.
