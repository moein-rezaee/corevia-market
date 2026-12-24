[فارسی](./market-payment-profile-decision-log.fa.md)

# Market Payment, Profile, and Signup Decisions

## Purpose
This document records decisions required before implementing payment, wallet top-up, OTP signup, and profile editing flows.

## Scope
- Service communication across Basket, Order, Payment, Invoice, Customer, Identity, OTP, and Notification.
- Architecture and product questions that must be resolved before implementation.
- Decision outcomes and their effect on the Market and UI roadmaps.

## Prerequisites
- Read the Market payment/profile roadmap and module-first roadmap before changing decisions.
- Record a decision outcome only after explicit approval.

## Configuration
- Do not record raw secrets, runtime endpoints, or credentials in this decision log.
- Evidence links must point to source specs, roadmaps, or test reports.

## Decision Backlog

### DEC-001 - Payment service communication model
Status: Accepted for fast path

Options:
- Direct synchronous APIs between the orchestrator and services.
- Event/outbox for post-payment steps.
- Hybrid model: synchronous calls for gateway redirect/result, events for notification and reconciliation.

Must decide:
- Which service owns orchestration.
- Timeout and retry policy for each call.
- Compensation or retry behavior when invoice succeeds but receipt fails.

Phase 2 decision:
- For the fast path, synchronous APIs are allowed for order create/update, payment start/verify, and invoice/receipt registration.
- Events are used for notification and reconciliation after the deterministic success point.
- Phase 2 does not introduce a dedicated orchestration service; communication debt remains in the module-first roadmap.
- Evidence: [Market shared payment rule spec](../specs/market-payment-profile-payment-rule.md)

### DEC-002 - Multi-device payment idempotency
Status: Accepted for design; implementation pending

Must decide:
- Idempotency key: `basketId`, `orderId`, `paymentIntentId`, or a composite key.
- Whether a second gateway attempt for an open OrderService order is blocked or returns the existing intent.
- Whether terminal states are immutable or can be reconciled.

Phase 2 decision:
- Checkout starts with `basketId` and must converge on one `orderId` and one active payment intent.
- The implementation payment intent must be controlled by `orderId + userId + non-terminal payment state`.
- Top-up needs a separate key such as `topUpIntentId` and must not depend on basket data.
- Terminal states are immutable; reconciliation only completes missing evidence or downstream documents.
- Evidence: [Market shared payment rule spec](../specs/market-payment-profile-payment-rule.md)

### DEC-003 - Basket/OrderService Order/Invoice state model
Status: Accepted for design; implementation pending

Must decide:
- Whether checkout creates an OrderService order before payment or only a payment intent.
- When the basket is locked.
- Whether the basket stays editable after failed payment or the OrderService order snapshot remains canonical.

Phase 2 decision:
- The order is created or reused in OrderService before gateway redirect.
- The basket is locked before external calls and the multi-device guard remains.
- Failed payment must fail payment/order where possible, while the registered OrderService order remains visible and auditable.
- Evidence: [Market shared payment rule spec](../specs/market-payment-profile-payment-rule.md)

### DEC-004 - Invoice and receipt registration order
Status: Accepted for design; implementation pending

Proposed rule:
- After successful gateway return, register Invoice first.
- Then register Receipt in a separate InvoiceService request.
- If Receipt fails, the successful payment must not be lost and needs retry/evidence.

Phase 2 decision:
- This order is the baseline for Phase 3/4.
- Current PaymentService implementation calls invoice only; receipt orchestration is a later-phase gap.
- Evidence: [Market shared payment rule spec](../specs/market-payment-profile-payment-rule.md)

### DEC-005 - SMS after successful order and top-up
Status: Open

Must decide:
- Whether SMS is in the current phase or a future roadmap item.
- Whether SMS is triggered after successful receipt or successful invoice.
- Whether NotificationService or product owns the template.

### DEC-006 - Unknown user signup after OTP
Status: Open

Must decide:
- Which temporary identity exists after OTP verification and before signup completion.
- Which natural-person fields are mandatory.
- How a newly verified phone number is matched against an existing customer.

### DEC-007 - Natural/legal person type immutability
Status: Proposed

Proposed rule:
- Person type is displayed in profile.
- Person type is not user-editable.
- A natural person cannot become legal from profile.
- A legal person cannot become natural from profile.

### DEC-008 - Fast stabilization before module-first refactor
Status: Proposed

Proposed rule:
- To close payment, profile, wallet top-up, and signup quickly, existing coupling is temporarily kept behind ports/adapters.
- HTTP between services is not fully removed in the fast path, but no new direct coupling may be added inside domain/application layers.
- Orchestration is handled as a lightweight workflow inside the current scope for now; a dedicated orchestration service decision is deferred to the module-first roadmap.
- Fast-path technical debt must link to the separate [Market Module-First Communication Roadmap](../roadmaps/services/market-module-first-communication-roadmap.md).
- This is temporary and must not be treated as the final ApiExposer or split-repo architecture.

Roadmap impact:
- Phase 2A is added to the payment roadmap for minimal stabilization ports/adapters.
- Business payment/profile implementation is unblocked sooner.
- Full communication refactor, shared removal, and ApiExposer readiness are handled in a separate roadmap.

## Run / Usage
Before executing each roadmap phase, related decisions must move from `Open` to `Accepted`, `Rejected`, `Deferred`, or `Superseded`, and evidence links must be recorded in the roadmap.

## Validation / Verification
- Each decision must have status, options, and roadmap impact.
- Accepted decisions must link to an implementation phase or spec.

## Troubleshooting
- If a decision has no owner or evidence yet, keep it `Open` or `Proposed`.
- If an outcome affects Invoice/Receipt ordering, idempotency, or person-type immutability, update the dependent roadmap in the same change.

## Change Log
- 2026-06-16: Created the initial decision backlog for payment, profile, and signup.

## Ownership
Product Engineering
