[فارسی](contracts.fa.md)
# ServiceDiscoveryExtension Contracts

English | [فارسی](contracts.fa.md)

## Public API

- `IServiceDiscoveryService`
  - `ResolveOneAsync(serviceName)` => `ServiceEndpoint?`
  - `ResolveAllAsync(serviceName)` => `IReadOnlyCollection<ServiceEndpoint>`
- `IServiceDiscoveryProviderFactory`
  - `GetDefault()`
  - `Get(providerName)`
  - `GetAll()`

## Behavioral Rules

- Empty `serviceName` MUST fail fast with `InvalidOperationException`.
- Unknown provider MUST fail fast with `InvalidOperationException`.
- Provider HTTP non-success status MUST fail fast with `InvalidOperationException`.
- Not-found service in provider MUST return empty results.

## Consumer Integration Rule

- Service consumers MUST use shared resolver helper `ResolveBaseUrlOrThrow` for discovery-first base-url resolution.
- Re-implementing local ad hoc resolver helpers in service code (for example local `ResolveServiceBaseUrl(...)`) is non-compliant.
- Fallback handling (legacy `*_BASE_URL`) must remain centralized in the shared resolver helper path.

## Consul Adapter Rules

- Query path: `v1/health/service/{service}?passing=true` when `RequirePassing=true`.
- When `ServiceDiscovery:Consul:Address` is not explicitly provisioned, the adapter MUST fallback to `CONSUL_HTTP_ADDR`.
- When `ServiceDiscovery:Consul:Token` is not explicitly provisioned, the adapter MUST fallback to `CONSUL_HTTP_TOKEN`.
- Endpoint mapping:
  - `Address`: `Service.Address` fallback to `Node.Address`
  - `Port`: `Service.Port`
  - `Status`: first check status
  - `NodeName`: `Node.Node`
- Node filtering:
  - when `Consul.BlockedNodeNames` has values, endpoints from those nodes MUST be excluded when at least one non-blocked endpoint exists.
  - when every resolved endpoint is blocked and `Consul.RequireNonBlockedNode=true`, provider MUST throw `InvalidOperationException`.

## Naming Rule

- Service names should follow: `nikplus-prd-online-shop-node-port`.
- Consumers should read target service names from centralized configuration instead of hardcoding.
