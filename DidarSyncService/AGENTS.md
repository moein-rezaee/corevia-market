# AGENTS - DidarSyncService

> ⚠️ **DEPRECATED** — DidarSyncService is superseded by the Didar provider in the `corevia-sync` repository. Do not add new features here. This service will be removed from corevia-market in a future cleanup once corevia-sync fully takes over. See corevia-sync for the active implementation.

## Scope

- Applies to all files under `DidarSyncService/`.
- Extends root-level and `docs/AGENTS.md` rules.

## Service Intent

- Own synchronization between Sepidar and Didar.
- Sync products from Sepidar to Didar.
- Sync orders from Didar to Sepidar.
- Follow the same provider/core separation, runtime safety, history, outbox, and snapshot discipline used by `WooSyncService`.
- Product sync is always normal/simple product sync. Attribute-based parent/variation logic is intentionally out of scope.

## Service Spec Location

- Service local OpenSpect documents live in `docs/specs/`.
- Each implementation phase must update the relevant files in `docs/specs/` in the same change.
- Phase documents live in `docs/specs/phases/` and must be treated as the implementation checklist.
