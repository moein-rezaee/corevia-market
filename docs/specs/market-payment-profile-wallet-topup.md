[فارسی](./market-payment-profile-wallet-topup.fa.md)

# Wallet Top-up Backend Flow

## Purpose
This spec closes phase 4 of the market payment/profile roadmap. Wallet top-up now follows the same payment rule as checkout: create an OrderService order/proforma before gateway redirect, start/verify payment in PaymentService, create the invoice in InvoiceService from that order, then create the receipt in InvoiceService from the registered invoice on successful return.

## Scope
- In scope: top-up contract, amount and confirmation rules, OrderService top-up order/proforma creation, PaymentService payment start, existing invoice from order and receipt from registered invoice result handling, and build evidence.
- Out of scope: success SMS, accounting wallet settlement beyond invoice/receipt, profile UI, external deploy, and live SEP/Sepidar mutation.

## Contracts
- User endpoint in PaymentService: `POST /v1/api/Payment/WalletTopUps`.
- User request accepts only optional `topUpIntentId`, `amount`, `confirmed`, `provider`, `returnUrl`, and `callbackUrl`.
- `confirmed = true` is required before payment starts.
- `amount` must be between `1000` and `500_000_000_000` Rials.
- PaymentService reads the verified phone from the `phone` claim and does not accept customerId from the UI.
- PaymentService creates or reuses the top-up order/proforma through `IOrderServiceClient.CreateWalletTopUpOrderAsync`.
- Internal OrderService endpoint: `POST /v1/api/Order/WalletTopUps`.
- OrderService resolves customer by phone through `ICustomerResolver` and creates the order through `IOrderRepository`.
- The top-up item, stock, currency, and sale type are resolved from CatalogService through `ICatalogResolver.GetDefaultsAsync`; neither the top-up caller nor OrderService configuration depends on hard-coded item/stock/delivery/address fields.
- After order creation, PaymentService runs the existing `StartPaymentCommand` with `OrderId`. The existing `orderId + userId` open-intent guard remains active and that same order is the invoice source.
- Successful verify uses the phase 3 path: payment becomes `Succeeded`, order becomes `Confirmed`, invoice is created in InvoiceService from the OrderService order/proforma, the registered `InvoiceId` is checkpointed, then receipt is created in a separate request using that invoice.
- Failed verify marks payment `Failed` and keeps the OrderService order for audit; PaymentService only attempts to mark the order `PaymentFailed`.

## Configuration
- OrderService has no wallet-top-up-specific item/stock/currency/saleType configuration.
- CatalogService endpoint `GET /v1/api/Defaults` must resolve `DefaultCurrencyId`, `DefaultStockId`, `DefaultSaleTypeId`, and `DefaultWalletTopUpItemId` from its own repositories.
- PaymentService still needs the phase 3 receipt setting: `ReceiptOrchestration:DefaultBankAccountId` or `PAYMENT_RECEIPT_BANK_ACCOUNT_ID`.

## State Model
| Step | Owner | State |
| --- | --- | --- |
| Confirm and amount validation | PaymentService | Payment does not start without confirmation |
| Resolve customer | OrderService | Customer is resolved from verified phone |
| Create top-up order/proforma | OrderService | Order/proforma exists before redirect and is the invoice source |
| Start payment | PaymentService | `Created` then `PendingVerification` |
| Duplicate start | PaymentService | Second open intent for the same order/user is rejected with `PaymentAlreadyInProgress` |
| Successful verify | PaymentService | `Succeeded`, order `Confirmed`, invoice from order/proforma then receipt from registered invoice |
| Failed verify | PaymentService | `Failed`, order remains for audit |

## Architecture Notes
- No direct SQL or database bypass was added.
- OrderService uses only `IOrderRepository`, `ICustomerResolver`, and `ICatalogResolver`.
- CatalogService resolves the wallet top-up item from item repositories and prefers a sellable service item.
- PaymentService uses the OrderService port plus existing repository/payment gateway flow; invoice payload must be derived from the OrderService-owned order/proforma, and receipt must not be created without a registered `InvoiceId`.
- The top-up contract does not take customerId or order-specific details from the UI; those details remain behind data-owner service resolvers.
- Durable top-up idempotency across restart remains fast-path debt; this phase has in-memory dedup by `topUpIntentId` and the persistent open-payment guard by `orderId + userId`.

## Validation / Verification
- `dotnet build PaymentService/PaymentService.Application/PaymentService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build PaymentService/PaymentService.Infrastructure/PaymentService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build CatalogService/CatalogService.Application/CatalogService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build CatalogService/CatalogService.Api/CatalogService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build OrderService/OrderService.Application/OrderService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build OrderService/OrderService.Infrastructure/OrderService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build OrderService/OrderService.Api/OrderService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`

## Evidence
- [Wallet top-up backend test report](./market-payment-profile-wallet-topup-test-report.md)
- Code references: `PaymentController.StartWalletTopUp`, `StartWalletTopUpCommandHandler`, `OrderServiceClient.CreateWalletTopUpOrderAsync`, `OrderController.CreateWalletTopUp`, `CreateWalletTopUpOrderCommandHandler`, and `GetDefaultsQueryHandler`.

## Troubleshooting
- `TopUpConfirmationRequired`: the UI must send `confirmed = true` after the confirmation screen.
- `PhoneNumberRequired`: the user token must contain the verified phone claim.
- `WalletTopUpCatalogDefaultsMissing`: CatalogService could not resolve the required top-up item, stock, currency, or sale type defaults.
- Missing receipt: check the PaymentService bank account setting as in phase 3.

## Change Log
- 2026-06-29: Clarified the top-up data dependency: invoice is created from the OrderService order/proforma and receipt creation runs after invoice registration using that invoice.
- 2026-06-16: Added phase 4 wallet top-up backend contract and evidence.

## Ownership
Product Engineering
