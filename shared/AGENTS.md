# AGENTS - Shared Libraries


Applies to `shared/` workspace.

## Spec Rule

- Global specs: `../docs/specs/`
- Feature-specific specs: use nearest `docs/specs/` folder where applicable.

## Runtime Platform Rule (Mandatory)

- Shared runtime stack for service configuration is standardized as:
  - `ConfigCenterExtension` for centralized non-sensitive config (Consul)
  - `SecretStoreExtension` for secrets (Vault)
  - `ConfigLoaderExtension` for bootstrap merge into `IConfiguration`
- Contracts between these extensions must remain compatible and versioned.
- Key mapping contract is mandatory:
  - Consul storage: slash-separated kebab-case
  - Runtime configuration key: colon-separated PascalCase
- Breaking changes to these extensions require synchronized updates to:
  - extension docs/specs,
  - consuming service docs/specs,
  - and root/docs AGENTS governance.

<!-- CHANGE_GOVERNANCE_BASELINE_2026_02_17 -->
## Change Governance (Mandatory)

- For every behavior/config/deployment change, evaluate version impact and bump versions when needed.
- Version bump policy:
  - Main environment files (real/main env, not example-only) must be updated when runtime behavior or deployment artifact changes.
  - Project file version metadata must be updated when release/version tracking requires it.
  - Environment version keys and project version values must stay synchronized.
- Spec-driven update policy:
  - If change affects behavior/contract/validation/error handling, update related specs in the same change.
  - If change affects implementation workflow/rules, update relevant AGENTS docs in the same change.
- Architecture and quality policy:
  - Keep implementation aligned with Clean Code principles.
  - Preserve Clean Architecture boundaries.
  - Support CQRS and Vertical Slice patterns simultaneously in service design.
  - Do not introduce changes that couple layers in a way that breaks these patterns.
