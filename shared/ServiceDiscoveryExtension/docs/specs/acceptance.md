# ServiceDiscoveryExtension Acceptance

English | [فارسی](acceptance.fa.md)

## Functional

- Registering `AddServiceDiscoveryExtension(configuration)` registers:
  - `IServiceDiscoveryProviderFactory`
  - `IServiceDiscoveryService`
  - Consul provider
- Resolving existing healthy service returns endpoint(s).
- Resolving unknown service returns empty/null.

## Error Handling

- Empty service name throws `InvalidOperationException`.
- Unknown provider name throws `InvalidOperationException`.
- Consul non-success HTTP response throws `InvalidOperationException`.

## Configuration

- Default provider is `Consul` when omitted.
- `Consul.TimeoutSeconds <= 0` is normalized to `5` seconds in HTTP client setup.
- If `ServiceDiscovery:Consul:Address` is not provisioned, the extension still resolves Consul address from `CONSUL_HTTP_ADDR`.
- If `ServiceDiscovery:Consul:Token` is not provisioned, the extension still resolves Consul token from `CONSUL_HTTP_TOKEN`.
- If `Consul.BlockedNodeNames` includes a node (for example `server`) and at least one non-blocked endpoint exists, blocked-node endpoints are excluded from results.
- If all endpoints are blocked and `Consul.RequireNonBlockedNode=true`, discovery throws `InvalidOperationException`.

## Documentation

- README EN/FA exists and references specs.
- Specs EN/FA exist and are cross-linked.
