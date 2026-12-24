[فارسی](./payment-platform-roadmap.fa.md) | [Parent](./roadmap.md)

# Market Payment Platform Master Roadmap

## Roadmap Links
- Parent: [Market Roadmap Entrypoint](./roadmap.md)
- Children:
  - [Market Payment/Profile Roadmap](./market-payment-profile-roadmap.md) — owns the payment business rule (checkout, wallet top-up, Invoice/Receipt ordering, SMS, payment-result UI).
  - [Payment Service Repo Migration and IranTarakonesh Provider Roadmap](./services/payment-service-repo-migration-roadmap.md) — owns the repo/infrastructure/CI-CD layer and the payment providers.
- Depends On: [Corevia Standards](http://gitlab.example.invalid/corevia/standards/-/blob/develop/README.md)

## Endpoint / Definition of Done
- Every change that reaches `PaymentService` through either child roadmap converges on one target state: an independent, multi-provider (Sep + IranTarakonesh) `PaymentService` that serves exactly the approved market business rule (owned by the Payment/Profile roadmap), with no behavioral divergence between providers.
- No decision or change in one child roadmap silently breaks an assumption recorded in the other without a cross-link and an update to this document.
- This document is coordination-only and has no execution phase of its own; execution always happens in one of the two child roadmaps.

## Purpose
Once payment work's nature split into two genuinely separate concerns — (1) the payment business rule (when Invoice/Receipt is created, which SMS is sent, what the UI shows) and (2) the repo/infrastructure/provider layer (which repo `PaymentService` lives in, which providers it has, how its CI/CD works) — these correctly became two independent roadmaps with their own decision logs and ownership (matching the existing `identity-service-mcp-roadmap` precedent, which also keeps its own decision log separate from the main market roadmap). This document exists precisely for that split: so that, with two roadmaps and two decision logs, their shared end goal is never lost, and neither one breaks an assumption about `PaymentService` without the other knowing.

## Scope
- Linking and coordinating between the payment business-rule roadmap and the repo/infrastructure/provider roadmap.
- Recording points where a decision in one of these two roadmaps affects assumptions held by the other (see Cross-Cutting Concerns).

Out of scope:
- Any execution phase, decision backlog, or technical spec of its own; all of that stays in the child roadmaps or their respective decision logs.

## Prerequisites
- Both child roadmaps (Payment/Profile and Payment Service Repo Migration) must be read before changing this document.

## Configuration
- This document has no independent values.yaml or phase.values.yaml (like the root `roadmap.md` itself); it only keeps links and coordination.

## Cross-Cutting Concerns
- **`IPaymentGateway` contract / Verify behavior:** any change the Repo Migration roadmap makes to the `StartAsync`/`VerifyAsync` signature or the idempotency model must be checked against the assumptions recorded in [market-payment-profile-payment-rule.md](../specs/market-payment-profile-payment-rule.md) (Idempotency Alignment section).
- **Invoice/Receipt ordering and post-processing side effects:** the Repo Migration roadmap has committed to carrying this behavior over unchanged (its Phase 2); any deviation must be recorded in both roadmaps at the same time.
- **Callback path:** the Payment/Profile roadmap reads `SEP_CALLBACK_URL`/`PAYMENT_RECEIPT_URL` from Vault/env; the new IranTarakonesh callback (`payment.example.invalid/IranTarakonesh/Callback`) must follow the same rule, not a separate one.
- **Final cutover:** Repo Migration roadmap's Phase 8 (removing the source from market) must not happen before the Payment/Profile roadmap has no open work tied to `PaymentService`'s current implementation; check its "Remaining" status before running Phase 8.

## Run / Usage
- For the payment business rule, wallet top-up, signup, and profile: [market-payment-profile-roadmap.md](./market-payment-profile-roadmap.md)
- For the PaymentService repo migration and the IranTarakonesh provider: [payment-service-repo-migration-roadmap.md](./services/payment-service-repo-migration-roadmap.md)
- For the full IranTarakonesh business spec: [payment-service-irantarakonesh-business-spec.md](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-business-spec.md)

## Validation / Verification
- Both Children links are reachable and valid.
- No new cross-cutting concern is added only inside one child roadmap without being recorded here as well.

## Troubleshooting
- If a decision in the Repo Migration roadmap affects payment business-rule behavior (Invoice/Receipt/SMS/idempotency), record that effect both in this document's Cross-Cutting Concerns and in both sides' decision logs.
- If the two roadmaps appear to conflict over an assumption, this document is not the final arbiter; open a new decision entry in the relevant decision log and link it here.

## Change Log
- 2026-09-14: Created this master roadmap after formally separating the repo/infrastructure/provider roadmap (`payment-service-repo-migration-roadmap`) from the payment business-rule roadmap (`market-payment-profile-roadmap`), so their shared goal is not lost.

## Ownership
Platform Engineering, Product Engineering
