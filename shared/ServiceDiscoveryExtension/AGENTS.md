# AGENTS - ServiceDiscoveryExtension

Applies to `shared/ServiceDiscoveryExtension/`.

## Spec Rule

- Keep extension-level specs in `docs/specs/`.
- Any behavior or contract change must update:
  - `docs/specs/overview.md`
  - `docs/specs/contracts.md`
  - `docs/specs/acceptance.md`

## Architecture Rule

- Keep ports in `Abstractions/`.
- Keep orchestration/domain logic in `Core/`.
- Keep provider-specific code in adapter folders (currently `Consul/`).
- New providers must be added without breaking existing public contracts.
