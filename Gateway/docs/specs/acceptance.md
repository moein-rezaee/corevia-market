[فارسی](./acceptance.fa.md)

# Gateway Runtime Migration Acceptance

## Scenario 1: Local Audit And Cleanup
- Given:
	- `Gateway.Api/appsettings.json`, real `.env`, `docker-compose.yml`, and `Program.cs` are audited
- When:
	- local hardcoded runtime secrets are removed
- Then:
	- non-sensitive fallback defaults remain in `appsettings.json`
	- bootstrap-only env keys remain in `.env`

## Scenario 2: Centralized Config And Secrets
- Given:
	- Consul prefix and Vault path are configured for `gateway`
- When:
	- service boots with valid `CONSUL_*`, `VAULT_*`, `CONFIG_CENTER_PREFIX`, and `SECRET_STORE_PATH`
- Then:
	- JWT/Swagger/SwaggerEndPoints config resolves from Consul
	- `JWT_SECRET` resolves from Vault

## Scenario 3: Discovery And Bootstrap
- Given:
	- Consul discovery registration exists for `gateway` with canonical operational identifiers:
	- `ServiceID=nikplus-prd-online-shop-gateway-5280`
	- `CheckID=service:nikplus-prd-online-shop-gateway-5280`
- When:
	- the service starts and `/health` remains healthy
- Then:
	- discovery entry is healthy and routable
	- bootstrap order remains `base sources -> AddConfigLoaderExtension(...) -> ocelot/swagger/jwt registrations`

## Scenario 4: Fallback Runability
- Given:
	- Consul/Vault provider connectivity is temporarily unavailable
- When:
	- service starts with local appsettings fallback defaults
- Then:
	- baseline gateway startup remains successful
	- warning logs indicate fallback mode without exposing secret values

## Last Updated
- 2026-04-14
