[فارسی](./market-payment-profile-wallet-topup-test-report.fa.md)

# Wallet Top-up Backend Test Report

## Purpose
Record phase 4 validation evidence for the wallet top-up backend.

## Scope
- In scope: build verification for PaymentService and OrderService changes made in phase 4.
- Out of scope: live gateway callback, external SEP/Sepidar calls, deploy, and browser end-to-end verification.

## Prerequisites
- Phase 4 changes exist in the working tree.
- Existing NuGet assets are available; commands were run with `--no-restore`.

## Configuration
- Build commands used `-maxcpucount:1`, `UseSharedCompilation=false`, and `nodeReuse:false`.
- No external provider credentials were used.

## Results
| Command | Result | Notes |
| --- | --- | --- |
| `dotnet build PaymentService/PaymentService.Application/PaymentService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warnings, 0 errors |
| `dotnet build PaymentService/PaymentService.Infrastructure/PaymentService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warnings, 0 errors |
| `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warnings, 0 errors |
| `dotnet build CatalogService/CatalogService.Application/CatalogService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | Existing nullability warnings in `ValidateItemsQueryHandler` and `GetPricesPagedQueryValidator` |
| `dotnet build CatalogService/CatalogService.Api/CatalogService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | Existing nullability warning in `CheckoutValidationController` |
| `dotnet build OrderService/OrderService.Application/OrderService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warnings, 0 errors |
| `dotnet build OrderService/OrderService.Infrastructure/OrderService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warnings, 0 errors |
| `dotnet build OrderService/OrderService.Api/OrderService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warnings, 0 errors |

## Acceptance Mapping
- Amount and confirmation: `StartWalletTopUpCommandHandler` rejects unconfirmed or out-of-range starts.
- OrderService order: `CreateWalletTopUpOrderCommandHandler` creates the top-up order through the repository before payment.
- Catalog resolution: top-up item, stock, currency, and sale type are resolved through `CatalogService` and `ICatalogResolver`; no manual config is used.
- Successful invoice/receipt: the existing phase 3 verify path also handles top-up orders and calls invoice then receipt separately.
- Failed result: failed verify marks payment `Failed` and does not delete the order.
- No order-specific dependency: UI sends only amount/confirm/provider/URLs; item/stock/currency/saleType are resolved from CatalogService and data-owner resolvers.
- Audit/notification readiness: order, payment, invoice, and receipt are auditable; SMS policy remains phase 6.

## Residual Risk
- Durable top-up idempotency across restart remains fast-path debt.
- Live order/invoice/receipt creation needs valid CatalogService top-up defaults and receipt bank account at runtime.
- Live SEP/Sepidar verification was not run because external mutation has a separate gate.

## Validation / Verification
- Build commands in the Results table passed.
- Roadmap validation runs after phase status update.

## Troubleshooting
- If build hangs without output, run `dotnet build-server shutdown` and retry with the Configuration flags.
- If `--no-restore` fails because assets are missing, restore only after package source/network access is confirmed.

## Change Log
- 2026-06-16: Added phase 4 verification report.

## Ownership
Product Engineering
