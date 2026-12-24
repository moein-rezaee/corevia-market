# AGENTS - OTPService


Service-specific instructions for agents working in `OTPService/`.

## Scope

- Applies to all files under `OTPService/`.
- Extends root-level and `docs/AGENTS.md` rules.

## Implementation Rules

- Keep architecture boundaries intact (Api/Application/Domain/Infrastructure).
- Do not break public API contracts without spec + changelog update.
- Keep environment and compose updates synchronized with behavior changes.
- For Notification upstream resolution, prefer `ServiceDiscovery:Services:Notification` and keep `NOTIFICATION_BASE_URL` as compatibility fallback when discovery provider is unavailable.


<!-- SERVICE_SPEC_LOCATION_2026_02_17 -->
## Service Spec Location

- Service local specs live in `docs/specs/` under this service directory.
- For cross-service rules, follow root specs in `../docs/specs/`.
- If this service behavior changes, update both code and local specs in the same change.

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
