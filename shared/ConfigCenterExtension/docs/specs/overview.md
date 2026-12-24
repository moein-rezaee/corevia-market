[فارسی](./overview.fa.md)

# ConfigCenterExtension Overview Spec

## Goal
Define a reusable extension contract for centralized non-sensitive configuration.

## Scope
- Provider-agnostic contracts for key/prefix reads.
- Default provider routing through a factory.
- Initial provider: Consul KV.
- Bootstrap registration is safe when composition registers the same provider more than once.

## Architecture
- Ports: `Abstractions/`
- Core: `Core/`
- Adapter: `Consul/`

## Non-Goals
- Secrets management.
- Consul service-discovery registration.

## Last Updated
- 2026-04-07
