[فارسی](./sepidardb-provider-development-roadmap.fa.md)

# SepidarDB provider development roadmap

## How this document relates to the others

Three documents cover three different scenarios that all touch the `SepidarDB` provider — read them together, but do not conflate their scope:

| Document | Scenario | Owner |
|---|---|---|
| [`corevia-sync/docs/specs/23-woocommerce-sepidar-capabilities-roadmap.md`](../../../corevia-sync/docs/specs/23-woocommerce-sepidar-capabilities-roadmap.md) | Onboarding the Itapazh customer onto the WooCommerce↔Sepidar sync pipeline (product/price/customer/order sync, the new quotation-receipt trigger). Customer- and Woo-specific. | Sync roadmap owner |
| [`woo-quotation-receipt-flow.md`](./woo-quotation-receipt-flow.md) | The cross-service contract for the *specific* new flow: Woo order → Sepidar quotation (`SLS.Quotation`) → durable event → receipt → accounting voucher. Defines the event identity, transaction boundary, and idempotency this new flow must have. | Same as above (spans `OrderService`/`InvoiceService`) |
| **This document** | Generic `SepidarDB` provider completeness/hardening that is **not** specific to Woo or to any one customer — gaps found while reading the code for the two documents above, but independent of them. | A separate engineer, tracked independently |

Concretely: the quotation-receipt flow in `woo-quotation-receipt-flow.md` needs *a* place to write a Sepidar receipt from a quotation. Item A below is about making the provider's generic standalone-receipt write path actually work for `SepidarDB` (it currently returns `501`) — but the quotation-receipt flow must not simply call that generic path as-is; it has its own idempotency identity (rooted in the quotation, not a client-supplied key) and must not fabricate an invoice reference. Whether/how it reuses the pattern from Item A is a decision for the flow's own design, made in `woo-quotation-receipt-flow.md`, not here. This document only guarantees the underlying provider building block itself is correct, tested, and safe under concurrency — independent of who ends up calling it.

## Scope

- Repo: `corevia-market`, mainly `InvoiceService.Infrastructure.SepidarDB` and `OrderService.Infrastructure.SepidarDB`. The `Sepidar` provider is shared across services (`InvoiceService`, `OrderService`, `CatalogService`, ...), so fixes here are not scoped to one customer.
- No new feature flag is required; each item ships additively.
- Configuration follows `corevia-market/AGENTS.md`: Consul-first for non-secret customer-scoped configuration, Vault-first for secrets.

## Item A — Complete the standalone receipt writer (`CreateStandaloneAsync`) for the `SepidarDB` provider

**Status: done, built and tested (2026-09-24).** `SepidarDbReceiptRepository.CreateStandaloneAsync` now writes for real, following `CreateBasedOnInvoiceAsync`'s proven pattern: serializable transaction, `SepidarDbWriteCoordinator.AcquireWriteLockAsync`, ID allocation through `FMK.spGetNextId`, real writes to `RPA.ReceiptHeader`/`ReceiptDraft`/`ReceiptPos`. Idempotency requires a caller-supplied `IdempotencyKey` (fails closed with `ReceiptIdempotencyKeyRequired` if missing) and is checked before insert via `ReceiptIdempotencyKey.ForStandalone` (Item B's shared component - see below). `IInvoiceAccountingWorkflow.EnsureReceiptStageAsync` is called only when the caller also supplied a real `InvoiceId`: unlike the invoice/quotation paths, a standalone receipt has no natural document reference, and that workflow method requires a resolvable `InvoiceId` - calling it unconditionally would throw for the (expected, common) case of a receipt with no invoice at all. There is no dedicated "standalone" accounting stage; adding one, if ever needed, is a separate decision outside this item's scope.

Verified with real `dotnet build`/`dotnet test`: `InvoiceService.Api` builds clean; `InvoiceService.Infrastructure.Tests` 41/42 pass (the one failure is the same pre-existing, unrelated `InvoiceApprovalBusinessFlowTests` failure documented throughout this roadmap - identical with or without this change).

## Item B — Unify receipt idempotency and add a database-level uniqueness guarantee

**Status: done (2026-09-24).** Split into two genuinely independent pieces - both now resolved:

- **Shared idempotency-key component (done, built and tested, 2026-09-24):** `InvoiceService.Domain.ValueObjects.ReceiptIdempotencyKey` is now the single place all three receipt-creation paths (invoice, quotation, standalone) build their idempotency `Guid` string from - `ForInvoice`/`ForQuotation`/`ForStandalone`. Each path keeps its own *business rule* (what identity the key is scoped to - invoice, quotation, or customer+client-key); only the *mechanics* of turning that identity into a string moved into one place. Covered by `ReceiptIdempotencyKeyTests.cs` (4 tests, all pass): stability, scoping, and no cross-kind collisions.
- **Database-level unique index on `RPA.ReceiptHeader`'s `Guid` column — decided: will not be implemented (2026-09-24):** this would have been the one item in this whole document that is not just an application-level change - a schema DDL change (`CREATE UNIQUE INDEX`) against the customer's live, production Sepidar database. It was scoped before this roadmap's sync-side sibling work (`woo-quotation-receipt-flow.md`, Stage 4/5) established, with field evidence from an existing customer, that *no* additional write footprint of any kind against a customer's live Sepidar SQL Server is acceptable - and a schema/index build is a substantially heavier operation than the row-level writes that prompted that rule (it can lock/rebuild a live table). The owner reviewed the three options and confirmed this sub-item is not important enough to justify that risk: option (a) - skip the DB-level constraint entirely and rely on application-level-only duplicate protection - is adopted. This matches every other receipt path's existing, shipped behavior, so no further work is planned here; revisit only if a concrete gap in the application-level protection surfaces in practice.

**Acceptance (met in full):** all three receipt paths derive their idempotency Guid from one shared component instead of duplicated logic; duplicate-receipt protection is application-level only, by deliberate decision.

## Item C — Persist the order idempotency key (`OrderService`)

**Status: done, built and tested (2026-09-24).** Deliberately **not** implemented with a new SQL Server database (unlike the sync roadmap's Woo outbox - see `woo-quotation-receipt-flow.md`, Stage 5): a customer-scoped `SepidarDB`-only or "own database" design would leave this gap open for every `SepidarRest` deployment and for any modular-monolith topology, neither of which is guaranteed to have a dedicated SQL Server database at all. Every `OrderService` deployment already has a cache service (`ICacheService`, `AddCacheExtension`), so that is what this reuses - the same technology `AsyncSepidarOrderRepository`'s own async-queued `SepidarRest` path already uses for exactly this purpose (`OrderSyncCacheKeys.Basket`), just generalized to `CreateOrderCommandHandler` so it also covers `SepidarDB` and `SepidarRest`'s *direct/synchronous* path (verified by code review: only the async-queued `SepidarRest` path had any persisted protection before this; the direct/synchronous `SepidarRest` path had exactly the same in-memory-only gap as `SepidarDB`).

Mechanism: Redis's atomic SET-if-not-exists (`ICacheService.TrySetAsync`, `SETNX`+TTL under the hood) is used as a claim - exactly one concurrent request for a given `BasketId` can win it, so two concurrent requests can never both create an order. The loser polls briefly for the winner's cached result; if the winner hasn't finished yet, it gets an explicit `409 OrderCreationInProgress` rather than either duplicating the order or hanging indefinitely. On any failure after claiming (including a Redis restart), the claim is released or simply expires via TTL - the worst case is identical to today's in-memory-only behavior, never worse. Entirely opt-in via `OrderIdempotencyOptions.Enabled` (Consul-first, default `false`); when disabled, `CreateOrderCommandHandler` is byte-for-byte the same in-memory/process-lifetime behavior as before. Deliberately **not** gated by provider (`SepidarDB` vs `SepidarRest`) - the risk this closes exists in both, per the code-review finding above.

Verified with real `dotnet build`/`dotnet test` against a real `ICacheService` implementation (in-memory, same atomic contract as Redis - not a mock): `OrderService.Api` builds clean; `OrderService.Infrastructure.Tests` includes `CreateOrderCommandHandlerIdempotencyTests.cs` (4 tests, all pass) covering disabled-mode behavior preserved unchanged, a repeat request after completion returning the cached result without re-creating, two genuinely concurrent requests for the same `BasketId` creating exactly one order, and a failed attempt releasing its claim so a retry succeeds.

## Change Log

- 2026-09-24: Roadmap complete. Item B's database-level unique index reviewed and decided against (owner: not worth the write-footprint risk on Sepidar's live database) - application-level protection only, matching the rest of the codebase.
- 2026-09-24: Item C done (Redis-backed, provider-independent, opt-in). Item A done. Item B's shared idempotency-key component done; its database-level unique index deliberately paused pending an explicit decision (see Item B).
- 2026-09-24: Document created, split out of `corevia-sync/docs/specs/23-woocommerce-sepidar-capabilities-roadmap.md` (former "Feature 5" narrative and checklist item 6) and from direct review of `CreateOrderCommandHandler.cs`.
