[فارسی](./market-payment-profile-notification-reconciliation.fa.md)

# Market Payment Success Notification and Reconciliation

## Purpose
This spec closes phase 6 of the market payment/profile roadmap. The goal is to send success SMS only after the deterministic success point and record the state needed to retry partial invoice, receipt, and notification workflows.

## Scope
- In scope: checkout and wallet top-up success SMS trigger, minimal receipt and notification state on Payment, retry through repeated verify, and build evidence.
- Out of scope: live customer SMS sending, live Consul/Vault mutation, a dedicated orchestration service, direct SQL, and a scheduled reconciliation batch job.

## Contracts
- After successful SEP verification, PaymentService marks the payment `Succeeded` and then continues post-payment orchestration.
- Wallet top-up deterministic order is: successful verification, standalone Receipt creation, then receipt SMS.
- Checkout deterministic order is: OrderService `Confirmed`, standalone Receipt creation, Invoice creation from quotation, then invoice SMS.
- Wallet receipt SMS is not sent before `ReceiptId` exists; checkout invoice SMS is not sent before both `ReceiptId` and `InvoiceId` exist.
- SMS is triggered through the new `INotificationServiceClient` port in PaymentService; the HTTP adapter lives in Infrastructure.
- The target endpoint is the existing NotificationService contract: `POST /v1/api/Notifications/Send`.
- Wallet top-up uses `PaymentSuccessNotification:WalletReceiptTemplateKey` with the NotificationService template key `PaymentWalletReceiptRegistered` (`bodyId=206405`).
- Checkout uses `PaymentSuccessNotification:CheckoutInvoiceTemplateKey` with the NotificationService template key `PaymentInvoiceRegistered` (`bodyId=180507`).
- Template parameters are ordered strings for provider `{0}`, `{1}`, ... substitution. Wallet receipt parameters are `amount` and refreshed `balance`. Checkout invoice parameters are `customerName`, `invoiceId`, `amount`, `date`, and refreshed `balance`.
- Checkout invoice SMS formats non-zero account balance as `(debtor/creditor) amount`; the template remains responsible for the trailing Rial unit.
- Checkout does not send a separate receipt SMS; wallet top-up does not send invoice SMS.
- The mobile number comes from the user's verified `phone` claim when payment starts; the UI does not send a free-form customerId or phone for checkout.
- Wallet top-up stores the same claimed phone used in phase 4 on the Payment record.

## Reconciliation Policy
| Failure point | Stored state | Retry path | Payment result |
| --- | --- | --- | --- |
| Invoice failure | `InvoiceId = Guid.Empty` and `LastOrchestrationError` | Repeated verify on a succeeded payment retries invoice creation | Payment remains successful |
| Receipt failure | `ReceiptId = null` and `LastOrchestrationError` | Repeated verify retries receipt creation before any SMS | Payment remains successful |
| Notification failure | `SuccessNotificationStatus = Failed` and `SuccessNotificationError` | Repeated verify after receipt exists retries SMS | Payment remains successful |
| Missing phone | `SuccessNotificationStatus = Failed` and `SuccessNotificationError = PhoneNumberMissing` | Traceable after identity/token correction | Payment remains successful |
| Notification disabled | `SuccessNotificationStatus = NotRequired` | No retry needed | Payment remains successful |

## State Model
- `Payment.ReceiptId` is stored after receipt creation so repeated verify does not create another receipt.
- `Payment.SuccessNotificationStatus` is one of `Pending`, `Sent`, `Failed`, or `NotRequired`.
- `Payment.SuccessNotificationAttemptedAt` and `Payment.SuccessNotificationError` audit the latest SMS attempt.
- `Payment.LastOrchestrationAttemptedAt` and `Payment.LastOrchestrationError` audit the latest post-payment orchestration attempt.

## Architecture Notes
- No direct SQL or database bypass was added.
- PaymentService remains the owner of payment lifecycle state.
- NotificationService communication is behind a domain port and Infrastructure adapter.
- NotificationService failure does not raise a payment-level failure; it only stores failure state.
- The schema change is represented through the EF model. Existing databases created with `EnsureCreated` need standard migration/rollout reconciliation in phase 7, not manual SQL.
- The real customer template and service discovery values are reconciled with Consul/Vault in phase 7.

## Configuration
- PaymentService:
  - `PaymentSuccessNotification:Enabled`
  - `PaymentSuccessNotification:WalletReceiptTemplateKey`
  - `PaymentSuccessNotification:CheckoutInvoiceTemplateKey`
  - `ServiceDiscovery:Services:Customer`
  - `ServiceDiscovery:Services:Notification`
- NotificationService:
  - `NotificationSms:Templates:PaymentWalletReceiptRegistered = 206405`
  - `NotificationSms:Templates:PaymentInvoiceRegistered = 180507`

## Validation / Verification
- `dotnet build PaymentService/PaymentService.Domain/PaymentService.Domain.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build PaymentService/PaymentService.Application/PaymentService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build PaymentService/PaymentService.Infrastructure.Postgres/PaymentService.Infrastructure.Postgres.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build PaymentService/PaymentService.Infrastructure/PaymentService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build NotificationService/NotificationService.Application/NotificationService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build NotificationService/NotificationService.Api/NotificationService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`

## Evidence
- [Notification/reconciliation test report](./market-payment-profile-notification-reconciliation-test-report.md)
- Code references: `VerifyPaymentCommandHandler`, `INotificationServiceClient`, `NotificationServiceClient`, `PaymentSuccessNotificationOptions`, `Payment.ReceiptId`, `Payment.SuccessNotificationStatus`.

## Troubleshooting
- `SuccessNotificationStatus = Failed`: inspect `SuccessNotificationError`; provider or template failure must not fail the payment.
- `ReceiptId = null`: check `ReceiptOrchestration:DefaultBankAccountId` and InvoiceService access.
- SMS was not sent but payment is successful: check `PaymentSuccessNotification:Enabled`, runtime template, CustomerService balance read, and the `phone` claim.

## Change Log
- 2026-07-08: Checkout invoice SMS balance now sends debtor/creditor status before the amount, and PaymentService closes the resolved Sepidar quotation id after direct invoice creation.
- 2026-06-30: Split payment SMS by wallet receipt (`206405`) and checkout invoice (`180507`) templates, with CustomerService read-only balance refresh for ordered template parameters.
- 2026-06-17: Added phase 6 success notification and reconciliation contract.

## Ownership
Product Engineering
