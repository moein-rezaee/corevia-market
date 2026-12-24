[فارسی](./contracts.fa.md)

# SepidarGateway Runtime Migration Contracts

## Local Audit Contract
- `appsettings.json` reviewed: Yes (`Sepidar`, `Jwt`, `Swagger`, `Cache`, `HttpClientRest` non-sensitive defaults)
- real `.env` reviewed: Yes (legacy local secrets removed)
- `docker-compose.yml` reviewed: Yes
- `Program.cs` reviewed: Yes (bootstrap order aligned)
- unused/duplicate local keys removed: Yes

## Classification Contract
- Consul-managed config keys:
	- `gateway/health/path`
	- `jwt/issuer`
	- `jwt/audience`
	- `sepidar/base-url`
	- `sepidar/generation-version`
	- `sepidar/register-device/endpoint`
	- `sepidar/register-device/integration-id-length`
	- `sepidar/users-login/endpoint`
	- `cache/default-provider`
	- `http-client-rest/default-provider`
	- `http-client-rest/timeout-seconds`
	- `http-client-rest/retry-count`
	- `http-client-rest/retry-base-delay-milliseconds`
	- `swagger/enabled`
	- `swagger/documents/0/{name,title,version,description}`
	- `swagger/security/{enable-bearer,description}`
	- `swagger/ui/{enable,route-prefix,expose-in-production,display-request-duration,enable-filter,default-models-expand-depth}`
- Vault-managed secret keys:
	- `LOGIN_USERNAME`
	- `LOGIN_PASSWORD`
	- `JWT_SECRET`
	- `CACHE_ENCRYPTION_KEY`
- Consul-managed discovery items:
	- service registration name: `sepidar-gateway`
	- service registration id: `nikplus-prd-online-shop-sepidar-gateway-5090`
	- service check id: `service:nikplus-prd-online-shop-sepidar-gateway-5090`
	- service health path: `/gateway/v1/api/Health`
	- service port metadata: `5090`
- local bootstrap-only keys retained:
	- `ASPNETCORE_ENVIRONMENT`
	- `ASPNETCORE_URLS`
	- `CONSUL_HTTP_ADDR`
	- `CONSUL_HTTP_TOKEN`
	- `CONFIG_CENTER_PREFIX`
	- `VAULT_ADDR`
	- `VAULT_TOKEN`
	- `SECRET_STORE_PATH`
	- `SEPIDAR_GATEWAY_APP_VERSION`

## Fallback Contract
- Local fallback defaults in `appsettings.json` are intentionally retained for non-sensitive SepidarGateway settings.
- Centralized Consul values have precedence when provider access is healthy.

## Diagnostic Logging Contract
- Downstream curl reconstruction runs only when Debug logging is enabled.
- Information-level production logs must not contain reconstructed downstream curl commands.
- Authorization values are masked before any Debug curl is formatted.

## Naming Contract
- Consul prefix:
	- `nikplus/online-shop/prd/sepidar-gateway`
- Consul relative key examples:
	- `sepidar/base-url`
	- `http-client-rest/timeout-seconds`
- Vault secret path:
	- `nikplus/online-shop/prd/sepidar-gateway`
- Vault secret key examples:
	- `LOGIN_PASSWORD`
	- `JWT_SECRET`

## Bootstrap Order Contract
- Base configuration sources are added before `AddConfigLoaderExtension(...)`: Yes
- `AddConfigLoaderExtension(...)` executes before JWT/cache/http/sepidar/ocelot registrations: Yes

## Verification Contract
- Provider readability verified with runtime credentials/tokens: Yes
- Injected keys verified in `IConfiguration`: Yes
- Discovery registration verified in Consul: Yes
- Discovery operational identifiers verified in Consul: Yes (`ServiceID` and `CheckID`)
- Smoke-tested endpoint(s):
	- `/gateway/v1/api/Health`
	- `/swagger`
	- `/`

## Last Updated
- 2026-08-05
