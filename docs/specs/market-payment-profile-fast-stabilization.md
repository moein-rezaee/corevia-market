[فارسی](./market-payment-profile-fast-stabilization.fa.md)

# Market Payment/Profile Fast Stabilization Ports and Workflow

## Purpose
This spec closes Phase 2A of the Market payment, profile, and signup roadmap. It freezes the fast-path coupling, defines the minimal ports/adapters, and records debt that must be cleaned up in the module-first roadmap.

## Scope
- In scope: checkout online payment, wallet top-up, invoice/receipt, OTP notification, and profile/signup at contract and workflow level.
- Out of scope: runtime code changes, enabling online checkout, creating a dedicated orchestration service, full ApiExposer refactor, `shared/*` removal, or external provider/deploy changes.

## Source Review
- `BasketService.Infrastructure/DependencyInjection.cs:84` through `:96` resolves Order and Payment dependencies through `IServiceDiscoveryService` and registers HTTP adapters behind `IOrderService` and `IPaymentService`.
- `BasketService.Domain/Ports/IOrderService.cs` and `IPaymentService.cs` hold the current checkout ports; this phase allows only those boundaries for the fast path.
- `BasketService.Infrastructure/ExternalServices/OrderServiceClient.cs:64` and `PaymentServiceClient.cs:61` build current HTTP endpoints inside Infrastructure, not inside application handlers.
- `PaymentService.Infrastructure/DependencyInjection.cs:32` through `:50` registers Invoice and Order HTTP adapters with discovery and M2M auth.
- `PaymentService.Domain/Ports/IInvoiceServiceClient.cs` currently has only `CreateInvoiceBasedOnQuotationAsync`; receipt does not yet have a separate port/adapter and must be added in Phase 3/4.
- `PaymentService.Infrastructure/ServiceClients/InvoiceServiceClient.cs:21` through `:43` only creates invoices and does not call the current `ReceiptController`.
- `IdentityService.Application/Features/Identity/Commands/Verify/VerifyCommandHandler.cs:28` verifies OTP through `IOtpClient`, so HTTP detail is not in application code.
- `IdentityService.Infrastructure/DependencyInjection.cs` and `OtpHttpClient` keep the temporary Identity -> OTP adapter.
- `OTPService.Infrastructure/Notification/NotificationHttpClient.cs:39` through `:66` resolves Notification through discovery or compatibility fallback, and `:122` sends SMS through NotificationService.

## Fast-Path Coupling Freeze
- No new direct dependency on URL, `IServiceDiscoveryService`, `HttpClient`, or another service implementation DTO may be added to domain/application.
- The fast path may keep current HTTP adapters in Infrastructure, but application/domain must see only capability-named ports.
- `BasketService` remains the checkout workflow owner for now: validate basket, create/reuse order, start payment, and redirect.
- `PaymentService` remains the result workflow owner for now: verify gateway result, update order, create invoice, and add receipt creation in later phases.
- `IdentityService` keeps OTP verification behind `IOtpClient` and completes signup/profile through the Customer contract in Phase 5.
- `OTPService` keeps notification behind `INotificationClient`; success-payment message text and timing are finalized in Phase 6.

## Minimal Ports
| Capability | Consumer | Fast-path port | Current adapter | Phase note |
| --- | --- | --- | --- | --- |
| Create/reuse checkout order | BasketService | `IOrderService.CreateOrderAsync` | `BasketService.Infrastructure.ExternalServices.OrderServiceClient` | Exists; durable idempotency remains Phase 3 work. |
| Start checkout payment | BasketService | `IPaymentService.StartPaymentAsync` | `BasketService.Infrastructure.ExternalServices.PaymentServiceClient` | Exists; Phase 3 must control open intents. |
| Update/read order after result | PaymentService | `IOrderServiceClient` | `PaymentService.Infrastructure.ServiceClients.OrderServiceClient` | Exists; naming is cleaned up in module-first roadmap. |
| Create invoice | PaymentService | `IInvoiceServiceClient.CreateInvoiceBasedOnQuotationAsync` | `PaymentService.Infrastructure.ServiceClients.InvoiceServiceClient` | Exists; receipt gap remains. |
| Create receipt | PaymentService | `IReceiptServiceClient` or invoice-port extension | None | Phase 3/4 must add a separate InvoiceService request. |
| Verify OTP | IdentityService | `IOtpClient` | `IdentityService.Infrastructure.Otp.OtpHttpClient` | Exists; unknown-user signup gets a Phase 5 contract. |
| Send OTP SMS | OTPService | `INotificationClient.SendSmsAsync` | `OTPService.Infrastructure.Notification.NotificationHttpClient` | Exists; success SMS policy is separate Phase 6 work. |
| Profile/customer lookup and update | Identity/UI composition | Customer/profile port | Partial/scattered | Phase 5 must record an explicit Customer/Identity contract. |

## Lightweight Workflow
Checkout:
1. `BasketService` validates and locks the basket.
2. `BasketService` creates or reuses the order before redirect through `IOrderService`.
3. `BasketService` starts payment through `IPaymentService` and returns only after a valid redirect URL exists.
4. `PaymentService` handles callback/verify idempotently, moves order to terminal business state, creates invoice, and adds separate receipt creation in Phase 3.

Top-up:
1. Profile amount and confirmation are validated in Phase 4.
2. Top-up gets a business key independent of basket.
3. The same order-before-payment rule is used, but the order request must not require item/stock/delivery assumptions.
4. Payment result keeps the same invoice-then-receipt ordering and the same policy that downstream failure must not fail an already successful bank payment.

Signup/Profile:
1. Identity verifies OTP.
2. If the phone has no complete profile, the user is routed to natural-person signup.
3. Customer/Profile contract in Phase 5 keeps person type display-only and immutable.

## Debt Register
| Debt | Kept for fast path | Cleanup roadmap |
| --- | --- | --- |
| Current ports in some services live under `Domain.Ports` and do not have independent contract packages. | Yes | [Market Module-First Communication Roadmap](../roadmaps/services/market-module-first-communication-roadmap.md) Phase 3 |
| HTTP adapters are still in the monorepo and depend on `shared/*`. | Yes | module-first Phase 4 and Phase 7 |
| `PaymentService` has no receipt port/adapter. | No, implementation Phase 3/4 must add it | payment roadmap Phase 3/4 |
| Durable payment-intent idempotency across restart/multi-device is incomplete. | Yes, limitation recorded | payment roadmap Phase 3/4 |
| Top-up does not yet have an OrderService contract independent of basket/item assumptions. | Yes | payment roadmap Phase 4 and module-first Phase 3 |
| Customer/Profile contract for unknown-user signup is not final. | Yes | payment roadmap Phase 5 |
| Success SMS for order/top-up has no final trigger policy yet. | Yes | payment roadmap Phase 6 and module-first Phase 6 |

## Acceptance
- Source review shows current URL/service-discovery usage is concentrated in Infrastructure adapters, and this phase adds no new coupling to domain/application.
- The fast path can start Phase 3 and Phase 4 with the current ports, provided receipt and top-up-specific contracts are added in those phases.
- Temporary items are recorded in the debt register and linked to the module-first roadmap.

## Verification
- Limited `rg` and source review covered BasketService, PaymentService, IdentityService, and OTPService.
- No runtime code changed in Phase 2A.
- `corevia-standards/bin/corevia-run validate --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-roadmap-phase.values.yaml`
- `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-roadmap-phase.values.yaml`

## Change Log
- 2026-06-16: Added Phase 2A fast stabilization ports/adapters, lightweight workflow, and debt register spec.

## Ownership
Product Engineering
