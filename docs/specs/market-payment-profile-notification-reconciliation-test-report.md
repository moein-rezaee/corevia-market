[فارسی](./market-payment-profile-notification-reconciliation-test-report.fa.md)

# Payment Notification/Reconciliation Test Report

## Purpose
Record phase 6 validation evidence for success SMS and retry/reconciliation of partial payment workflows.

## Scope
- In scope: build verification for PaymentService and NotificationService plus source review of the trigger path.
- Out of scope: live SMS sending, live SEP callback, live Sepidar call, deploy, and external mutation.

## Prerequisites
- Phase 6 changes are present in the working tree.
- Existing NuGet assets are available; commands were run with `--no-restore`.

## Configuration
- Build commands used `-maxcpucount:1`, `UseSharedCompilation=false`, and `nodeReuse:false`.
- No external provider credentials were used.
- No direct SQL or manual database mutation was performed.

## Results
| Command | Result | Notes |
| --- | --- | --- |
| `dotnet build PaymentService/PaymentService.Domain/PaymentService.Domain.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning, 0 error |
| `dotnet build PaymentService/PaymentService.Application/PaymentService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning, 0 error |
| `dotnet build PaymentService/PaymentService.Infrastructure.Postgres/PaymentService.Infrastructure.Postgres.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning, 0 error |
| `dotnet build PaymentService/PaymentService.Infrastructure/PaymentService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning, 0 error |
| `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | Existing `ConsoleLoggerOptions.IncludeScopes` warning in shared Logging |
| `dotnet build NotificationService/NotificationService.Application/NotificationService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning, 0 error |
| `dotnet build NotificationService/NotificationService.Api/NotificationService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | Existing unused-field warning in shared PushNotificationExtension |

## Acceptance Mapping
- SMS after deterministic success: `VerifyPaymentCommandHandler` triggers SMS only after successful verify, confirmed order, invoice, and stored receipt.
- SMS failure does not fail payment: `NotificationServiceClient` maps failure to `NotificationSendResult(false, ...)`, and the handler only stores `SuccessNotificationStatus = Failed`.
- Receipt failure retry: while `ReceiptId` is empty, repeated verify on a succeeded payment retries receipt creation.
- Notification failure retry: while notification is not `Sent` and receipt exists, repeated verify retries SMS.
- No duplicate receipt: after `ReceiptId` is stored, repeated verify does not create another receipt.
- Architecture: NotificationService communication is behind a port and adapter; no direct SQL or repository bypass was added.

## Residual Risk
- Live SMS sending depends on a valid runtime template and was not externally mutated in this phase.
- Existing PaymentService databases need standard rollout/migration for the new state fields; no manual SQL was performed and this must be covered in phase 7 reconciliation.
- Current reconciliation runs through repeated verify; a scheduled batch job was out of scope for this phase.

## Validation / Verification
- Every command in the Results table passed.
- Source review confirmed SMS is not sent before receipt and SMS failure does not throw a successful payment into failure.

## Change Log
- 2026-06-17: Added phase 6 verification report.

## Ownership
Product Engineering
