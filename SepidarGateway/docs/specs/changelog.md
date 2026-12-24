[فارسی](./changelog.fa.md)

# SepidarGateway Spec Changelog

## 0.4.10 (2026-09-17)
- Logged the real Sepidar response body (`HttpRequestFailedException.Data["BodySnippet"]`) when the automatic re-login in self-heal fails, instead of only the generic "HTTP request failed with status code 400" message. This was needed live: once 0.4.9 made the real `RegisterAsync` call happen, Sepidar started rejecting the re-registration for the already-approved device serial with `400`, and without the body the operator has no way to know why.
- Bumped SepidarGateway runtime version metadata to `1.0.44`.

## 0.4.9 (2026-09-17)
- Fixed a bug in the 0.4.8 self-heal logic that made it a no-op: before triggering a real re-login, `TryRefreshSessionAsync` re-read the cached session and returned early whenever it had *any* non-empty `Authorization` -- but the stale, just-rejected session always has a non-empty `Authorization` too, so the real `RegisterDeviceAndLoginAsync` call was skipped every time and the handler retried with the same expired token. It now only treats the cache as "already refreshed by a concurrent request" when the cached `Authorization` differs from the one that just failed.
- Bumped SepidarGateway runtime version metadata to `1.0.43`.

## 0.4.8 (2026-09-17)
- `SepidarHeadersHandler` now self-heals: when a downstream call to the real Sepidar ERP returns `401`, the handler automatically re-runs `RegisterDeviceAndLoginAsync` once, reusing the same already-approved device serial already stored in the cached session (no new registration code required), replaces the cached session, and retries the original request once.
- If the automatic re-login itself fails (for example because Sepidar rejects that serial outright with something like a `412` device-mismatch error), the original error response is returned unchanged; that case cannot self-heal and needs a new device registration code from the operator.
- A process-wide `SemaphoreSlim` prevents concurrent requests from racing into multiple simultaneous re-logins.
- Bumped SepidarGateway runtime version metadata to `1.0.42`.

## 0.4.7 (2026-09-09)
- Removed the legacy Vault mount from appsettings; runtime provider paths remain environment-owned.
- Bumped SepidarGateway runtime version metadata to `1.0.41`.

## 0.4.6 (2026-09-06)
- Applied a two-minute Ocelot timeout to every downstream route that calls the Sepidar REST server, preventing the implicit 90-second cutoff during slow catalog reads.
- Raised the local HTTP client default timeout to 120 seconds so it matches the production contract.
- Bumped SepidarGateway runtime version metadata to `1.0.40`.

## 0.4.5 (2026-09-06)
- Aligned the Sepidar generation version with production configuration `112`.
- Bumped SepidarGateway runtime version metadata to `1.0.39`.

## 0.4.4 (2026-08-05)
- Moved downstream curl reconstruction from Information to Debug while preserving authorization masking.
- Added bounded Docker JSON logging (`20m`, five files) to the service Compose definition.
- Bumped SepidarGateway runtime version metadata to `1.0.37`.

## 0.4.3 (2026-06-30)
- Added the write proxy route for standalone receipts at `POST /v1/api/Receipts/` so InvoiceService can register wallet top-up receipts and checkout receipts before invoice creation.
- Bumped SepidarGateway runtime version metadata to `1.0.34`.

## 0.4.2 (2026-04-14)
- Synchronized local service version sources to `1.0.30` (`SepidarGateway.Api.csproj` and `SepidarGateway.Api/.env`).
- Verified real runtime provider readability on server for `nikplus/online-shop/prd/sepidar-gateway`:
  - Consul KV read succeeded with runtime token.
  - Vault secret read returned `200`.
- Registered canonical sepidar-gateway discovery entry in Consul and verified passing health:
  - `ServiceID=nikplus-prd-online-shop-sepidar-gateway-5090`
  - `CheckID=service:nikplus-prd-online-shop-sepidar-gateway-5090`

## 0.4.1 (2026-04-12)
- Added API startup wiring for `ServiceDiscoveryExtension` so sepidar-gateway registration/health lifecycle is managed through the shared discovery extension.
- Kept centralized bootstrap order (`ConfigLoaderExtension` before config-dependent registrations) unchanged.

## 0.4.0 (2026-04-09)
- Migrated SepidarGateway runtime bootstrap to centralized providers (`ConfigLoaderExtension`, `ConfigCenterExtension`, `SecretStoreExtension`).
- Added shared six-key CI bootstrap provider injection in deploy workflow with service suffix derivation (`.../sepidar-gateway`).
- Centralized non-sensitive Sepidar/Jwt/Cache/HttpClientRest/Swagger config in Consul.
- Centralized `LOGIN_USERNAME`, `LOGIN_PASSWORD`, `JWT_SECRET`, and `CACHE_ENCRYPTION_KEY` in Vault.
- Added Consul discovery registration contract for `sepidar-gateway` with `/gateway/v1/api/Health`.


## 0.3.0 (2026-02-17)
- Replaced generic baseline with service-logic aware spec content.
- Added explicit responsibility/dependency/negative-scenario contract notes.

## 0.2.0 (2026-02-17)
- Completed service-level baseline specs (`overview`, `contracts`, `acceptance`).

## 0.1.0
- Initial service-level spec baseline.
