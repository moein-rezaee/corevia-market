[فارسی](overview.fa.md)
# ServiceDiscoveryExtension Overview

English | [فارسی](overview.fa.md)

## Purpose

Provide a shared abstraction for service discovery so services can resolve runtime endpoints without hardcoding internal base URLs.

## Scope

- In-scope:
  - provider abstraction
  - Consul-based implementation
  - DI registration and configuration binding
- Out-of-scope:
  - service registration lifecycle management
  - retries/circuit-breakers for downstream calls

## Architecture

- `Abstractions`: contracts for provider/factory/service
- `Core`: options, endpoint model, factory, service facade
- `Consul`: provider implementation using Consul health API

## Configuration Contract

Root section: `ServiceDiscovery`

- `DefaultProvider` (string, default: `Consul`)
- `Consul.Enabled` (bool)
- `Consul.Address` (string)
- `Consul.Token` (string, optional)
- `Consul.RequirePassing` (bool)
- `Consul.TimeoutSeconds` (int)
- `Consul.BlockedNodeNames` (string array, optional)
- `Consul.RequireNonBlockedNode` (bool, default: `false`)

If `ServiceDiscovery:Consul:Address` is omitted, the extension reuses the shared runtime bootstrap key `CONSUL_HTTP_ADDR`.
If `ServiceDiscovery:Consul:Token` is omitted, the extension reuses the shared runtime bootstrap key `CONSUL_HTTP_TOKEN`.

When `Consul.BlockedNodeNames` contains node names (for example `server`), discovery excludes endpoints resolved from those nodes.
If all resolved endpoints are on blocked nodes and `Consul.RequireNonBlockedNode=true`, discovery fails fast.
