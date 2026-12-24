[فارسی](./market-payment-profile-checkout-payment.fa.md)

# Market Checkout Payment Backend Flow

## Purpose
This spec closes Phase 3 of the Market payment/profile roadmap. It records the checkout backend implementation for online payment, Decapost collect-on-delivery, deterministic payment result handling, and the invoice-then-receipt orchestration order.

## Scope
- In scope: Basket checkout backend, Decapost collect-on-delivery metadata, OrderService order/proforma-before-redirect rule, PaymentService open-intent guard, successful invoice from OrderService and receipt from the registered invoice, failed payment state handling, and verification evidence.
- Out of scope: wallet top-up, success SMS, frontend payment result page, external deployment, and a dedicated orchestration service.

## Prerequisites
- Phase 2 shared payment rule and Phase 2A fast stabilization specs are accepted.
- BasketService, OrderService, PaymentService, and InvoiceService are available through the existing ports/adapters.
- PaymentService runtime configuration can provide a Sepidar bank account business id for receipt creation.

## Contracts
- `BasketService` accepts `DeliveryMethodType.CodPost` as "Decapost collect-on-delivery" when the configured delivery method is active. `BaseCost` remains `0`, so shipping does not increase checkout totals.
- `BasketService` accepts `PaymentMethod.Online` and still rejects the invalid combination `CodPost + PayInStore`.
- `BasketService` locks the basket, creates or reuses an `OrderService` order/proforma, then starts `PaymentService` before returning a gateway redirect URL.
- `PaymentService` blocks a second open payment intent for the same `orderId + userId` while a payment is `Created` or `PendingVerification`.
- `PaymentService` verifies the gateway result, marks success as `Succeeded`, marks failure as `Failed`, and attempts to update the order to `PaymentFailed` without deleting the order.
- On success, `PaymentService` updates the order to `Confirmed`, asks `InvoiceService` to create the invoice from the OrderService order/proforma, checkpoints the registered `InvoiceId`, then creates the receipt through a separate `InvoiceService` receipt request using that invoice.

## Configuration
- Receipt creation requires `ReceiptOrchestration:DefaultBankAccountId` in PaymentService configuration.
- The value must be a Sepidar `bankAccount` business id accepted by InvoiceService.
- If the value is missing, the bank payment remains successful, invoice state is persisted when available, and receipt orchestration is logged for retry instead of failing the payment.

## Run / Usage
- Checkout callers set `deliveryMethod = 2` for Decapost collect-on-delivery and `paymentMethod = 1` for online payment.
- BasketService creates the order and starts PaymentService; callers follow the returned redirect URL.
- PaymentService callback/verify completes order, invoice, and receipt orchestration.

## State Model
| Step | Owner | State |
| --- | --- | --- |
| Basket validation | BasketService | `Active` basket only |
| Checkout lock | BasketService | `Locked` prevents concurrent devices |
| Order/proforma registration | OrderService | order/proforma exists before gateway redirect and is the invoice source |
| Payment start | PaymentService | `Created` then `PendingVerification` |
| Duplicate start | PaymentService | second open intent returns `PaymentAlreadyInProgress` |
| Successful verify | PaymentService | `Succeeded`, order `Confirmed`, invoice created from order/proforma, receipt created from the registered invoice |
| Failed verify | PaymentService | `Failed`, order update attempted as `PaymentFailed`, order remains visible |
| Retry verify | PaymentService | terminal state is returned; missing invoice/receipt orchestration is retried |

## Implementation Notes
- No direct URL, service discovery, or HTTP client dependency was added to domain/application layers.
- Receipt support was added by extending the existing InvoiceService port and infrastructure adapter; invoice and receipt remain two separate HTTP requests.
- `Payment.InvoiceId` remains the persisted orchestration checkpoint. Invoice creation depends on the OrderService order/proforma; receipt creation is performed as a separate InvoiceService request after invoice creation using that `InvoiceId`, without adding ad-hoc schema changes to PaymentService.
- Full durable idempotency across all restart, provider, and receipt-retry edge cases still belongs to the module-first/payment hardening backlog, but this phase blocks duplicate open gateway intents using persisted payment state.

## Validation / Verification
- `dotnet build PaymentService/PaymentService.Application/PaymentService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build BasketService/BasketService.Application/BasketService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build PaymentService/PaymentService.Infrastructure/PaymentService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build BasketService/BasketService.Api/BasketService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`

## Evidence
- [Checkout payment backend test report](./market-payment-profile-checkout-payment-test-report.md)
- Code references: BasketService checkout/payment-method handlers, PaymentService start/verify handlers, PaymentService InvoiceService client, and PaymentService PostgreSQL persistence.

## Troubleshooting
- `PaymentAlreadyInProgress`: refresh the current order/payment state instead of starting another gateway redirect.
- Missing receipt: verify `ReceiptOrchestration:DefaultBankAccountId` or `PAYMENT_RECEIPT_BANK_ACCOUNT_ID` is configured with a valid Sepidar bank account business id.
- Payment failed but order exists: use the order/payment audit trail; the order is intentionally retained.

## Change Log
- 2026-06-29: Clarified the checkout data dependency: invoice is created from the OrderService order/proforma and receipt creation runs after invoice registration using that invoice.
- 2026-06-16: Added Phase 3 checkout payment backend contract, state model, configuration note, and verification evidence.

## Ownership
Product Engineering
