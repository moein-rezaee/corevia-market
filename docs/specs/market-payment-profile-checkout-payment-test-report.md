[فارسی](./market-payment-profile-checkout-payment-test-report.fa.md)

# Checkout Payment Backend Test Report

## Purpose
Record Phase 3 verification evidence for the Market checkout payment backend.

## Scope
- In scope: build verification for BasketService and PaymentService projects changed by Phase 3.
- Out of scope: live gateway callback, external Sepidar/SEP calls, deployment, and end-to-end browser verification.

## Prerequisites
- Phase 3 implementation changes are present in the working tree.
- Existing NuGet assets are available; commands were run with `--no-restore`.

## Configuration
- Build commands use `-maxcpucount:1`, `UseSharedCompilation=false`, and `nodeReuse:false` to avoid stale MSBuild server locks.
- No external provider credentials were used.

## Run / Usage
- Run the commands listed in the results table from the `corevia-market` repository root.

## Results
| Command | Result | Notes |
| --- | --- | --- |
| `dotnet build PaymentService/PaymentService.Application/PaymentService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warnings, 0 errors |
| `dotnet build BasketService/BasketService.Application/BasketService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 1 existing warning in `ApplyCouponCommandHandler.cs` |
| `dotnet build PaymentService/PaymentService.Infrastructure/PaymentService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warnings, 0 errors |
| `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warnings, 0 errors |
| `dotnet build BasketService/BasketService.Api/BasketService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | Existing Basket DB initializer nullability warning and shared Logging warning |

## Acceptance Mapping
- Retryable/auditable success: `Payment.InvoiceId` persists invoice completion, receipt creation is logged as a separate InvoiceService request, and duplicate open gateway intents are blocked.
- Retryable/auditable failure: failed verification persists `Failed` and attempts `PaymentFailed` on the existing order.
- Multi-device duplicate prevention: BasketService keeps basket lock semantics, and PaymentService blocks duplicate open payment intents for `orderId + userId`.
- Decapost zero impact: `CodPost` delivery method is active with `BaseCost = 0`.

## Residual Risk
- Live receipt creation requires a valid `ReceiptOrchestration:DefaultBankAccountId` in PaymentService runtime configuration.
- Durable receipt retry needs a formal PaymentService schema/migration path before adding a persisted receipt checkpoint.
- Live SEP/Sepidar contract verification was not executed in this phase because external mutation/deploy gates remain separate.

## Validation / Verification
- The build commands in the results table passed.
- `corevia-standards/bin/corevia-run validate --pattern roadmap.create-or-update --values corevia-market/.corevia/operations/market-payment-profile-roadmap.values.yaml` passed.
- `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-roadmap-phase.values.yaml` now reports Phase 4 as the first open phase.

## Troubleshooting
- If a build appears stuck with no output, run `dotnet build-server shutdown` and rerun with the flags listed in Configuration.
- If `--no-restore` fails because assets are missing, run restore only after confirming package source/network access.

## Change Log
- 2026-06-16: Added Phase 3 verification report.

## Ownership
Product Engineering
