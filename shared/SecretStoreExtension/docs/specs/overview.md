[فارسی](./overview.fa.md)

# SecretStoreExtension Overview Spec

## Goal
Define a reusable extension contract for secrets management using ports and adapters.

## Scope
- Provider-agnostic contracts for secret read/write.
- Default provider routing through a factory.
- Initial provider: Vault KV v2.
- Bootstrap registration is safe when composition registers the same provider more than once.

## Architecture
- Ports: `Abstractions/`
- Core: `Core/`
- Adapter: `Vault/`

## Non-Goals
- Secret rotation workflows.
- Vault policy lifecycle management.

## Last Updated
- 2026-04-07
