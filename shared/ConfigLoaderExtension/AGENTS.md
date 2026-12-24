# AGENTS - ConfigLoaderExtension

Applies to `shared/ConfigLoaderExtension/`.

## Spec Rule

- Keep extension-level specs in `docs/specs/`.
- Any behavior or contract change must update:
  - `docs/specs/overview.md`
  - `docs/specs/contracts.md`
  - `docs/specs/acceptance.md`

## Architecture Rule

- Keep ports/contracts in `Abstractions/`.
- Keep transformation/orchestration logic in `Core/`.
- Keep service registration and public extension API in `DependencyInjection.cs`.
- Keep compatibility with existing `ConfigCenterExtension` and `SecretStoreExtension` contracts.

## Naming Rule

- Extension public API must remain `AddConfigLoaderExtension(...)`.
- Root namespace, assembly name, and project folder name must stay `ConfigLoaderExtension`.
- Consul key mapping contract must remain stable:
  - Input path format: slash-separated kebab-case.
  - Output IConfiguration key format: colon-separated PascalCase.

## Documentation Governance Rule

- Any behavior or contract update must refresh both language docs/spec pairs:
  - `README.md` + `README.fa.md`
  - all files under `docs/specs/*.md` + `docs/specs/*.fa.md`
- Keep versions synchronized with `ConfigLoaderExtension.csproj`.
