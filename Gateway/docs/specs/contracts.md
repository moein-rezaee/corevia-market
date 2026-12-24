[فارسی](./contracts.fa.md)

# Gateway Runtime Migration Contracts

## Local Audit Contract
- `appsettings.json` reviewed: Yes (`Jwt`, `Swagger`, `SwaggerEndPoints` non-sensitive defaults)
- real `.env` reviewed: Yes (legacy local secret key removed)
- `docker-compose.yml` reviewed: Yes
- `Program.cs` reviewed: Yes (bootstrap order aligned)
- unused/duplicate local keys removed: Yes

## Classification Contract
- Consul-managed config keys:
	- `jwt/issuer`
	- `jwt/audience`
	- `swagger/enabled`
	- `swagger/documents/0/{name,title,version,description}`
	- `swagger/ui/{enable,route-prefix,expose-in-production,display-request-duration,enable-filter,default-models-expand-depth,show-extensions}`
	- `swagger-end-points/<index>/key`
	- `swagger-end-points/<index>/config/0/{name,version,url}`
- Vault-managed secret keys:
	- `JWT_SECRET`
- Consul-managed discovery items:
	- service registration name: `gateway`
	- service registration id: `nikplus-prd-online-shop-gateway-5280`
	- service check id: `service:nikplus-prd-online-shop-gateway-5280`
	- service health path: `/health`
	- service port metadata: `5280`
- local bootstrap-only keys retained:
	- `ASPNETCORE_URLS`
	- `CONSUL_HTTP_ADDR`
	- `CONSUL_HTTP_TOKEN`
	- `CONFIG_CENTER_PREFIX`
	- `VAULT_ADDR`
	- `VAULT_TOKEN`
	- `SECRET_STORE_PATH`
	- `GATEWAY_APP_VERSION`

## Fallback Contract
- Local fallback defaults in `appsettings.json` are intentionally retained for non-sensitive gateway settings.
- Centralized Consul values have precedence when provider access is healthy.
- If centralized `SwaggerEndPoints` data is malformed/incompatible, gateway startup must remain available; aggregated Swagger UI can be skipped with error logging.

## Naming Contract
- Consul prefix:
	- `nikplus/online-shop/prd/gateway`
- SwaggerEndPoints schema contract (mandatory):
	- `SwaggerEndPoints` must bind as an array, not a dictionary/object.
	- Valid key shape example:
		- `swagger-end-points/0/key=identity`
		- `swagger-end-points/0/config/0/url=http://identity-service:5270/swagger/v1/swagger.json`
	- Invalid key shape example (forbidden):
		- `swagger-end-points/identity/config/0/url=...`
	- Rationale:
		- named-object shapes can cause startup-time key collisions in `SwaggerForOcelot` and break gateway availability.
- Other Consul relative key examples:
	- `swagger/ui/show-extensions`
- Vault secret path:
	- `nikplus/online-shop/prd/gateway`
- Vault secret key examples:
	- `JWT_SECRET`

## Bootstrap Order Contract
- Base configuration sources are added before `AddConfigLoaderExtension(...)`: Yes
- `AddConfigLoaderExtension(...)` executes before JWT/swagger/ocelot registrations: Yes

## Verification Contract
- Provider readability verified with runtime credentials/tokens: Yes
- Injected keys verified in `IConfiguration`: Yes
- Discovery registration verified in Consul: Yes
- Discovery operational identifiers verified in Consul: Yes (`ServiceID` and `CheckID`)
- Malformed centralized `SwaggerEndPoints` does not crash gateway process: Yes (aggregated Swagger UI degrades gracefully)
- Smoke-tested endpoint(s):
	- `/health`
	- `/swagger`
	- `/`

## Last Updated
- 2026-04-14
