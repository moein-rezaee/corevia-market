# AGENTS - PushNotificationExtension

Applies to `shared/PushNotificationExtension/`.

## Spec Rule

- Keep extension-level specs in `docs/specs/`.
- Any behavior or contract change must update:
  - `docs/specs/overview.md`
  - `docs/specs/contracts.md`
  - `docs/specs/acceptance.md`

## Architecture Rule

- Keep public contracts in the extension abstractions/interfaces folder.
- Keep orchestration and runtime logic in core/services folders.
- Keep dependency registration and extension API in `DependencyInjection.cs`.

## Documentation Governance Rule

- Keep bilingual documentation pairs synchronized (`.md` + `.fa.md`).
- Keep extension specs and changelog updated in the same change.
