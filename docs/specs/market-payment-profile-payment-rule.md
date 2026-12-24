[فارسی](./market-payment-profile-payment-rule.fa.md)

# Market Shared Payment Rule

## Purpose
This spec closes Phase 2 of the Market payment/profile roadmap. It records the read-only audit of the current shop payment flow, the reusable payment rule boundary, and the orchestration/idempotency alignment needed before checkout and wallet top-up implementation.

## Scope
- In scope: payment rule design for Market checkout and wallet top-up, source references, state alignment, idempotency keys, and phase handoff to Phase 2A/3/4.
- Out of scope: enabling online checkout, changing the tested shop flow, adding receipt orchestration, adding wallet top-up APIs, or introducing a dedicated orchestration service.

## Source Audit
- `BasketService.Application/Features/Baskets/Commands/Checkout/CheckoutBasketCommandHandler.cs:54` currently rejects `PaymentMethod.Online` with `OnlinePaymentDisabled`. Phase 2 therefore must not claim online checkout is already enabled.
- `CheckoutBasketCommandHandler.cs:64` through `:69` blocks checkout when the basket is already `Locked`, `CheckedOut`, or not `Active`; this is the current multi-device guard.
- `CheckoutBasketCommandHandler.cs:322` through `:329` locks the basket before external order/payment calls.
- `CheckoutBasketCommandHandler.cs:370` onward creates an OrderService order before starting online payment.
- `CheckoutBasketCommandHandler.cs:421` through `:435` starts PaymentService only after order creation and passes `OrderId`, `Amount`, `Provider`, `ReturnUrl`, and `CallbackUrl`.
- PaymentService must not forward checkout `CallbackUrl` to SEP; SEP merchant `RedirectUrl` is the Vault/env-owned `SEP_CALLBACK_URL`, and callback completion redirects the buyer to Vault/env `PAYMENT_RECEIPT_URL`.
- Per the SEP document, `RedirectUrl` is sent in the token request, its maximum length is 2083 characters, and tokens expire after 20 minutes by default; the current service does not send `TokenExpiryInMin` and does not enable `GetMethod=true`.
- Per Shaparak merchant requirements, the merchant domain and outbound server IP must be registered with the PSP/Shaparak records and updated operationally when they change; the public callback must use valid HTTPS.
- `OrderService.Application/Features/Orders/Commands/Create/CreateOrderCommandHandler.cs:20` through `:22` keeps an in-memory dedup map and lock keyed by `BasketId` for 24 hours.
- `CreateOrderCommandHandler.cs:41` through `:66` returns an existing order for a repeated `BasketId` before or inside the lock.
- `PaymentService.Application/Features/Payments/Commands/Start/StartPaymentCommandHandler.cs` creates a payment in `Created`, calls the provider, then moves it to `PendingVerification`.
- `PaymentService.Application/Features/Payments/Commands/Verify/VerifyPaymentCommandHandler.cs:45` through `:57` treats `Succeeded` as idempotent and retries missing invoice orchestration.
- `VerifyPaymentCommandHandler.cs:89` through `:99` sets successful payment to `Succeeded` and updates Order/Invoice.
- `VerifyPaymentCommandHandler.cs:100` through `:120` sets failed verification to `Failed` and tries to mark the order as `PaymentFailed`.
- `VerifyPaymentCommandHandler.cs:131` through `:186` updates the order to `Confirmed` and creates an invoice, while preventing orchestration failure from failing an already successful bank payment.
- `InvoiceService.Api/Controllers/ReceiptController.cs` exposes `POST /v1/api/Receipt/BasedOnInvoice`, but PaymentService does not call it today.

## Shared Rule
The reusable rule is a payment intent lifecycle around a business document:

1. Validate the business request and resolve customer, amount, and canonical business key.
2. Create or reuse a canonical OrderService order before redirecting to the gateway.
3. Start a PaymentService payment linked to `OrderId` and the requesting `UserId`.
4. Redirect only after the payment reaches `PendingVerification`.
5. Verify gateway return exactly once per payment intent through the backend callback; repeated verify calls must return terminal state without creating duplicate downstream documents.
6. On success, mark payment `Succeeded`, move the order to `Confirmed`, create invoice, then create receipt in a separate InvoiceService request in later implementation phases.
7. On failure, mark payment `Failed`, mark the order `PaymentFailed` when possible, and keep the OrderService order visible/auditable.

## Checkout Versus Top-up
- Checkout input comes from a basket snapshot: items, address, delivery method, sale type, currency, stock, and catalog validation.
- Checkout idempotency starts with `basketId` and must converge on one `orderId` and one active payment intent.
- Top-up input comes from profile: requested amount, confirmation, user/customer identity, and a top-up purpose.
- Top-up must not assume product items, stock, delivery method, or basket state. It still needs an OrderService-backed document so invoice/receipt and panel audit follow the same rule.
- Both flows share provider start, callback/verify, terminal payment states, invoice then receipt ordering, and notification/reconciliation handoff.

## Orchestration Alignment
- Fast path owner: keep orchestration as a lightweight workflow in existing service boundaries for Phase 2A/3/4; do not add a new orchestration service in Phase 2.
- Synchronous calls are allowed for redirect/result-critical steps: OrderService create/update, PaymentService start/verify, InvoiceService invoice/receipt.
- Events remain suitable for notification and reconciliation after the deterministic success point.
- A bank-successful payment must not be reverted to failed because invoice, receipt, or notification fails. Those failures require retry/evidence.
- Receipt creation is a known gap in the current implementation and belongs to Phase 3/4, not Phase 2.

## Idempotency Alignment
- Checkout business key: `basketId`.
- Payment intent key for checkout: `orderId + userId + non-terminal payment state`; Phase 3 should either return the existing open intent or block a second gateway redirect.
- Top-up business key: a future `topUpIntentId` or equivalent stable request id, not basket-specific data.
- Terminal states `Succeeded`, `Failed`, `Cancelled`, and `Expired` must be treated as immutable user-facing results; reconciliation may append missing invoice/receipt evidence without creating another successful payment.
- The current OrderService in-memory `BasketId` dedup is useful but not sufficient for durable idempotency across restarts; Phase 3/4 should make the key durable or register the limitation explicitly.

## Acceptance
- Existing shop/checkout implementation remains unchanged by this phase; only documentation and roadmap evidence are updated.
- Market checkout and wallet top-up can both use the rule without making top-up depend on basket/order item assumptions.
- The current gaps are explicit: online checkout disabled in BasketService, receipt not called from PaymentService, and durable payment intent idempotency still required in implementation phases.

## Verification
- Read-only source review was performed against BasketService, OrderService, PaymentService, and InvoiceService references listed above.
- No runtime code path was edited in Phase 2.
- `corevia-run plan --pattern roadmap-phase.execute` should now discover Phase 2A as the next open phase after roadmap closure.

## Change Log
- 2026-06-27: Added SEP/Shaparak notes for token lifetime, `RedirectUrl` length, HTTPS, and merchant domain/IP registration.
- 2026-06-27: Added the runtime-owned SEP callback/receipt redirect rule: `SEP_CALLBACK_URL` and `PAYMENT_RECEIPT_URL` are Vault/env values and request URLs are not trusted for bank routing.
- 2026-06-16: Added Phase 2 shared payment rule design and source audit evidence.

## Ownership
Product Engineering
