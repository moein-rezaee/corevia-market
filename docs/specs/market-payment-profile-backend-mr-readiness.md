[فارسی](./market-payment-profile-backend-mr-readiness.fa.md) | [Roadmap](../roadmaps/services/market-payment-profile-delivery-roadmap.md)

# Market Payment/Profile Backend MR Readiness Report

## Purpose
This report is the Phase 2 evidence for the payment/profile delivery roadmap. The phase covered targeted build/test validation, source review, diff/secret review, and backend MR readiness. No MR mutation, push, merge, publish, deploy, or external mutation was performed.

## Execution
- Pattern: `roadmap-phase.execute`
- Phase: `Phase 2 - Backend MR Readiness`
- Approval run id: `20260618-135752-0d7f57e30b`
- Date: 2026-06-18
- Scope: `BasketService`, `OrderService`, `PaymentService`, `InvoiceService`, `CustomerService`, `IdentityService`, `OTPService`, `NotificationService`

## Build and Test Evidence
No standalone test project was found for the targeted services, so executable validation was completed through targeted API builds.

Environment note: default `dotnet build ... --no-restore` for several APIs returned `Build FAILED` after about five minutes without diagnostic errors or warnings. The stable command form below passed with `UseSharedCompilation=false` and `maxcpucount=1`; results are recorded from those commands.

| Service | Command | Result |
| --- | --- | --- |
| BasketService | `dotnet build BasketService/BasketService.Api/BasketService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 2 warnings |
| OrderService | `dotnet build OrderService/OrderService.Api/OrderService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 3 warnings |
| PaymentService | `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 1 warning |
| InvoiceService | `dotnet build InvoiceService/InvoiceService.Api/InvoiceService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 5 warnings |
| CustomerService | `dotnet build CustomerService/CustomerService.Api/CustomerService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 1 warning |
| IdentityService | `dotnet build IdentityService/IdentityService.Api/IdentityService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 0 warnings |
| OTPService | `dotnet build OTPService/OTPService.Api/OTPService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 0 warnings |
| NotificationService | `dotnet build NotificationService/NotificationService.Api/NotificationService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 1 warning |

Warnings did not fail compilation and are mostly existing nullable, obsolete, or async-without-await warnings. No targeted test project was found with `*Test*.csproj` or `*.Tests.csproj` patterns.

## Source Review Summary
Checkout:
- `BasketService.Api.Controllers.MeController.Checkout` reads user id and phone claim, then passes delivery/payment/return/callback values into the command.
- `CheckoutBasketCommandHandler` enforces the Decapost COD/payment-method combination rule, self-heals customer/address state, blocks duplicate basket items, and rejects guest checkout.
- Basket payment method validation is enum-based.

Wallet top-up:
- `PaymentController.StartWalletTopUp` is protected by `PaymentSelf` and maps `StartWalletTopUpRequest` into the command.
- `StartWalletTopUpCommandHandler` validates phone, confirmation, amount range, and provider, then creates/reuses the top-up order through OrderService before payment redirect.
- `OrderController.CreateWalletTopUp` is protected by `OrderServiceAccess`, and `CreateWalletTopUpOrderCommandHandler` resolves customer/catalog defaults and creates the online quotation/order.

Payment result, receipt, and notification:
- `VerifyPaymentCommandHandler` enforces payment ownership for user-facing verify, marks the order confirmed on success, creates invoice and receipt, and attempts success SMS after receipt.
- Bank failure marks the order `PaymentFailed` and keeps the payment failed.
- Lightweight retry/reconciliation is supported by re-verifying succeeded payments with incomplete orchestration.

Signup/profile:
- `CustomerService.Api.Controllers.MeController` exposes profile status, signup with verified phone, and profile update.
- Profile update rejects `CustomerType` changes with `customer_type_immutable`.
- `SignupRealCustomerProfileCommandHandler` normalizes phone, checks duplicate customer/national id, validates city/province, and creates the real customer plus initial address.

Identity seed/runtime:
- `IdentityService.Api/appsettings.json` adds `order.write` and `notification.send` scopes for `payment-service`.
- The previous runtime reconciliation report records Consul/Vault mapping and seed alignment.

## Diff and Secret Review
- `git diff --check origin/develop...HEAD -- BasketService OrderService PaymentService InvoiceService CustomerService IdentityService OTPService NotificationService Gateway shared`: pass.
- Targeted backend diff contains 70 files.
- secret scan limited to the feature diff for raw secret/password/token values: pass.
- `PaymentService.Api/.env` and `.env.example` empty runtime values and do not add concrete secrets in the new diff.
- Some old/example secrets exist in docs outside this feature diff. They are not a Phase 2 regression, but should be handled by a separate repo-wide cleanup.

## Defects
| ID | Severity | Area | Status | Owner | Description | Required action |
| --- | --- | --- | --- | --- | --- | --- |
| BE-MR-001 | Blocker | OrderService wallet top-up idempotency | Closed in source; runtime readback gate remains before deploy | Backend/Platform | Top-up order dedup was held only in process memory. After a restart or across multiple instances, a repeated `TopUpIntentId` could create another order/quotation. The current Market order-creation path is `SepidarRest`, so the fix must not depend on SepidarDB. | Phase 3 replaced the in-memory top-up dedup path with shared `CacheService` idempotency. `ICacheService.TrySetAsync<T>` was added in both Market shared CacheService and Corevia Kit Cache; Redis implements it through `SET NX` with TTL. OrderService uses only the shared cache abstraction, stores minimal non-secret intent state, and keeps config loading through `AddConfigLoaderExtension(...)`. Consul/Vault provisioning/readback remains a separate pre-deploy operational gate because external mutation was not approved in this phase. |
| BE-MR-002 | Medium | Build command ergonomics | Open | Backend/DevEx | `dotnet build --no-restore` with default settings behaves like a hang and fails after about five minutes without diagnostics in this environment. | Record the stable `/p:UseSharedCompilation=false /m:1` command in the MR checklist or separately fix the MSBuild shared compilation/concurrency issue. |

## Required Fix Architecture
- The valid Market order-creation path is currently `SepidarRest`; SepidarDB must not be the basis for this blocker fix.
- OrderService must not use a Redis client directly; it must consume the official `shared/CacheService` abstraction.
- `ICacheService` now exposes `TrySetAsync<T>` for race-free create-if-absent. Redis implements it with `SET NX` and TTL. Memory implementation is only local/test parity and is not acceptable for multi-instance runtime guarantees.
- The cache value stores non-secret minimal state only: `TopUpIntentId`, `UserId`, `Amount`, `Status`, `CreatedAt`, and `Order` once completed. Phone is not cached.
- The cache key is `order:wallet-topup:intent:{TopUpIntentId}` with configurable TTL under `Order:WalletTopUp:IdempotencyTtlMinutes`.
- OrderService must keep calling `AddConfigLoaderExtension(...)` before options binding and config-dependent service registration. This already exists in `OrderService.Api/Program.cs` and must be preserved.
- Non-sensitive config such as `Cache:DefaultProvider`, `Cache:Providers:Redis:Host`, `Cache:Providers:Redis:Port`, `Cache:Providers:Redis:DefaultDatabase`, and `Order:WalletTopUp:IdempotencyTtlMinutes` must be read from Consul, with appsettings/env only as lower-priority fallbacks.
- Redis/cache secrets such as `REDIS_PASSWORD` or equivalent `Cache:Providers:Redis:Password` must be read from Vault. If missing in customer Consul/Vault, provision and read back with separate approval before deploy/test.
- Fix verification must pass builds and source review must show no direct Redis/StackExchange.Redis path was added to OrderService.

## Phase 3 Fix Evidence - 2026-06-18
- Market shared CacheService: added `ICacheService.TrySetAsync<T>`; Redis provider uses `StringSetAsync(..., When.NotExists)` with TTL; Memory provider has process-local parity for local/test.
- Corevia Kit Cache: matching `TrySetAsync<T>` contract and Redis/Memory provider behavior were added to prevent drift from the Market shared extension.
- OrderService wallet top-up handler now claims `order:wallet-topup:intent:{TopUpIntentId}` through shared `ICacheService.TrySetAsync` before creating the SepidarRest quotation/order.
- Concurrent retries for the same intent read/poll the shared cache and return the completed `OrderDto`; conflicting reuse of the same `TopUpIntentId` with a different user or amount returns conflict and does not create another order.
- If order creation fails before a SepidarRest order is created, the claim is removed so a valid retry can proceed. If the order is already created and completion-cache write fails, the claim is intentionally retained to avoid immediate duplicate creation.
- `OrderService.Api/Program.cs` still calls `AddConfigLoaderExtension(...)` before `WalletTopUpIdempotencyOptions` binding and cache registration.
- Appsettings contains only non-sensitive fallback defaults for `Order:WalletTopUp:{IdempotencyTtlMinutes,PendingWaitMilliseconds,PendingPollMilliseconds}`. Consul-first runtime provisioning/readback for these keys and Vault-first Redis/cache secrets remains a separate pre-deploy gate.
- Source review: `rg -n "StackExchange.Redis|ConnectionMultiplexer|IDatabase" OrderService -S` returned no matches.
- Builds passed:
  - `dotnet build OrderService/OrderService.Api/OrderService.Api.csproj /p:UseSharedCompilation=false /m:1`
  - `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj /p:UseSharedCompilation=false /m:1`
  - `dotnet build shared/CacheService/CacheService.csproj /p:UseSharedCompilation=false /m:1`
  - `dotnet build packages/Cache/Corevia.Kit.Cache.Abstractions/Corevia.Kit.Cache.Abstractions.csproj /p:UseSharedCompilation=false /m:1`
  - `dotnet build packages/Cache/Corevia.Kit.Cache.Providers.Redis/Corevia.Kit.Cache.Providers.Redis.csproj /p:UseSharedCompilation=false /m:1`
  - `dotnet build packages/Cache/Corevia.Kit.Cache.Providers.Memory/Corevia.Kit.Cache.Providers.Memory.csproj /p:UseSharedCompilation=false /m:1`

## MR Plan
MR mutation was not approved in this phase. After `BE-MR-001` is fixed through the architecture above, suggested command plan:
```sh
git -C corevia-market status --short --branch
git -C corevia-market diff --check origin/develop...HEAD -- BasketService OrderService PaymentService InvoiceService CustomerService IdentityService OTPService NotificationService Gateway shared
dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1
dotnet build OrderService/OrderService.Api/OrderService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1
```

Creating or updating the GitLab MR requires separate approval.

## Acceptance Result
- Backend readiness assessment is complete, but the MR is not yet review-ready; blocker `BE-MR-001` is recorded for remediation in Phase 3.
- All executed and skipped tests have evidence: pass.
- No raw secret exists in the backend diff: pass.

## Change Log
- 2026-06-18: Corrected Phase 2 result from simple fail to completed readiness assessment with blocker moved to Phase 3.
- 2026-06-18: Recorded Phase 2 build/source/secret review and wallet top-up idempotency blocker.
