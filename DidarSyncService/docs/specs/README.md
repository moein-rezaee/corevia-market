[فارسی](./README.fa.md) | [English](./README.md)

# DidarSyncService OpenSpect

> ⚠️ **DEPRECATED** — DidarSyncService is superseded by the Didar provider in the `corevia-sync` repository. Do not add new features here. This service will be removed from corevia-market in a future cleanup once corevia-sync fully takes over. See corevia-sync for the active implementation.

This folder is the phased design source for `DidarSyncService`. Each implementation context should complete one phase, add or update the tests for that phase, and update these documents in the same change.

## Reading Order

1. `overview.md`: service purpose, boundaries, and main flows.
2. `contracts.md`: domain, adapter, runtime, persistence, and API contracts.
3. `acceptance.md`: acceptance scenarios that define Done.
4. `phases/00-roadmap.md`: implementation phases with required deliverables and spec updates.
5. `phases/13-sync-correctness-and-runtime-migration.md`: corrective OpenSpec for sync correctness, WooSync parity, runtime migration, and shared customer failure handling.
6. `changelog.md`: design and implementation changes.

## OpenSpect Rules

- Every behavioral change must update `overview`, `contracts`, or `acceptance` in the same PR/change.
- A phase is Done only when its checklist is complete and the changelog is updated.
- If a Didar or Sepidar contract becomes clearer during implementation, the assumption in this document must become a firm contract.
- Attribute-based WooSync logic must not be moved into this service.
