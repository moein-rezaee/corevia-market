[فارسی](./acceptance.fa.md)

# SepidarGateway Runtime Migration Acceptance

## Scenario 1: Local Audit And Cleanup
- Given:
	- `SepidarGateway.Api/appsettings.json`, real `.env`, `docker-compose.yml`, and `Program.cs` are audited
- When:
	- local hardcoded runtime secrets are removed
- Then:
	- non-sensitive fallback defaults remain in `appsettings.json`
	- bootstrap-only env keys remain in `.env`

## Scenario 2: Centralized Config And Secrets
- Given:
	- Consul prefix and Vault path are configured for `sepidar-gateway`
- When:
	- service boots with valid `CONSUL_*`, `VAULT_*`, `CONFIG_CENTER_PREFIX`, and `SECRET_STORE_PATH`
- Then:
	- Sepidar/Cache/HttpClientRest/Jwt/Swagger config resolves from Consul
	- `LOGIN_USERNAME`, `LOGIN_PASSWORD`, `JWT_SECRET`, and `CACHE_ENCRYPTION_KEY` resolve from Vault

## Scenario 3: Discovery And Bootstrap
- Given:
	- Consul discovery registration exists for `sepidar-gateway` with canonical operational identifiers:
	- `ServiceID=nikplus-prd-online-shop-sepidar-gateway-5090`
	- `CheckID=service:nikplus-prd-online-shop-sepidar-gateway-5090`
- When:
	- the service starts and `/gateway/v1/api/Health` remains healthy
- Then:
	- discovery entry is healthy and routable
	- bootstrap order remains `base sources -> AddConfigLoaderExtension(...) -> jwt/cache/http/sepidar registrations`

## Scenario 4: Fallback Runability
- Given:
	- Consul/Vault provider connectivity is temporarily unavailable
- When:
	- service starts with local appsettings fallback defaults
- Then:
	- baseline SepidarGateway startup remains successful
	- warning logs indicate fallback mode without exposing secret values

## Scenario 5: Bounded Production Diagnostics
- Given SepidarGateway runs with Production logging defaults
- When a downstream request is forwarded
- Then no reconstructed curl command is emitted at Information level
- And enabling Debug emits only a representation with masked authorization

## Last Updated
- 2026-08-05
