[فارسی](./market-payment-profile-runtime-reconciliation.fa.md)

# Market Payment/Profile Runtime Reconciliation Report

## Purpose
This report is the Phase 7 evidence for the Market payment/profile roadmap: runtime config diff, local-source cleanup, Identity seed-data alignment, PaymentService database migration, and required Consul/Vault mapping before merge request.

## Source Diff Summary
- PaymentService runtime changes versus `develop` include `SepGateway:BaseUrl`, `ServiceDiscovery:Services:Notification`, `ServiceDiscovery:Services:Catalog`, `PaymentSuccessNotification`, and `ReceiptOrchestration:DefaultBankAccountId`.
- Identity seed changes cover current-customer signup, payment verify, and PaymentService M2M scopes.
- Payment schema changes add receipt and notification/reconciliation state columns to `Payments`.

## Local Source Cleanup
- `PaymentService.Api/appsettings.json` keeps only non-sensitive defaults and sample config shape.
- `PaymentService.Api/.env` and `.env.example` are tracked, but carry no real runtime values.
- No raw secret, Vault token, Consul token, password, terminal credential, or live Sepidar bank account value is stored in source.
- If the service runs without Consul/Vault, appsettings and runtime environment can provide the required values.
- If the service runs with Consul/Vault, `AddConfigLoaderExtension()` runs after `AddJsonFile()` and `AddEnvironmentVariables()`, and centralized values are added through `AddInMemoryCollection()` with higher `IConfiguration` priority.

## Consul Mapping
Prefix: `nikplus/online-shop/prd/payment-service`

| IConfiguration key | Consul key | Classification | Value status |
| --- | --- | --- | --- |
| `SepGateway:BaseUrl` | `sep-gateway/base-url` | non-sensitive config | `https://sep.shaparak.ir` |
| `ServiceDiscovery:Services:Notification:ServiceName` | `service-discovery/services/notification/service-name` | non-sensitive config | `nikplus-prd-online-shop-notification-service-5260` |
| `ServiceDiscovery:Services:Notification:ServiceNames` | `service-discovery/services/notification/service-names` | non-sensitive config | `nikplus-prd-online-shop-notification-service-5260,notification-service` |
| `ServiceDiscovery:Services:Notification:Scheme` | `service-discovery/services/notification/scheme` | non-sensitive config | `http` |
| `PaymentSuccessNotification:Enabled` | `payment-success-notification/enabled` | non-sensitive config | `true` |
| `PaymentSuccessNotification:WalletReceiptTemplateKey` | `payment-success-notification/wallet-receipt-template-key` | non-sensitive config | `PaymentWalletReceiptRegistered` |
| `PaymentSuccessNotification:CheckoutInvoiceTemplateKey` | `payment-success-notification/checkout-invoice-template-key` | non-sensitive config | `PaymentInvoiceRegistered` |
| `ServiceDiscovery:Services:Customer:ServiceName` | `service-discovery/services/customer/service-name` | non-sensitive config | `nikplus-prd-online-shop-customer-service-5265` |
| `ServiceDiscovery:Services:Customer:ServiceNames` | `service-discovery/services/customer/service-names` | non-sensitive config | `nikplus-prd-online-shop-customer-service-5265,customer-service` |
| `ServiceDiscovery:Services:Customer:Scheme` | `service-discovery/services/customer/scheme` | non-sensitive config | `http` |
| `ServiceDiscovery:Services:Catalog:ServiceName` | `service-discovery/services/catalog/service-name` | non-sensitive config | `nikplus-prd-online-shop-catalog-service-5267` |
| `ServiceDiscovery:Services:Catalog:ServiceNames` | `service-discovery/services/catalog/service-names` | non-sensitive config | `nikplus-prd-online-shop-catalog-service-5267,catalog-service` |
| `ServiceDiscovery:Services:Catalog:Scheme` | `service-discovery/services/catalog/scheme` | non-sensitive config | `http` |
| `ReceiptOrchestration:DefaultBankAccountId` | `receipt-orchestration/default-bank-account-id` | non-sensitive operational config | live Sepidar `bankAccount` business id for `BankAccountID=5`; not stored in repo appsettings |

Required update command shape on the deploy host, without storing tokens in source:

```sh
curl -fsS -X PUT -H "X-Consul-Token: $CONSUL_HTTP_TOKEN" \
  --data '<value>' \
  "$CONSUL_HTTP_ADDR/v1/kv/nikplus/online-shop/prd/payment-service/<consul-key>"
```

## Vault Mapping
Mount: `nikplus/online-shop`
Path: `prd/payment-service`

| Key | Classification | Source policy |
| --- | --- | --- |
| `JWT_SECRET` | secret | Vault/runtime only |
| `SERVICE_AUTH_CLIENT_SECRET` | secret | Vault/runtime only |
| `POSTGRES_PASSWORD` | secret | Vault/runtime only |
| `SEP_TERMINAL_ID` | secret | Vault/runtime only |
| `SEP_TERMINAL_PASSWORD` | secret | Vault/runtime only |
| `SEP_CALLBACK_URL` | secret/runtime URL | Vault/runtime only |
| `PAYMENT_RECEIPT_URL` | secret/runtime URL | Vault/runtime only |

This phase did not extract a new concrete secret value from source. Existing values must remain in Vault and be read back; the receipt bank-account value and payment callback/receipt URLs are not present as concrete repository values and must be supplied from valid customer runtime data.

Production URL evidence:
- `SEP_CALLBACK_URL` must be set in Vault to `https://nikplusco.ir/v1/api/Payment/Callback/Sep`.
- `PAYMENT_RECEIPT_URL` must be set in Vault to `https://nikplusco.ir/checkout/result`.
- The SEP document identifies `https://report.sep.ir/` as the transaction reporting portal, not as the canonical place to configure `RedirectUrl`. Merchant domain/IP registration or changes must go through SEP/PSP/acquirer operations.
- Shaparak requirements expect the merchant domain and IP to be known to the PSP; changing the callback domain without PSP coordination is not allowed.

## Identity Seed Alignment
- Added `Customer.Me.Customer.Post` for current-user signup and mapped it to the `Customer` role and `customer.self` scope.
- Mapped `Payment.Verify` to `payment.self` so user payment return/verify matches the current policy.
- Completed `payment-service` M2M client scopes with `order.write`, `notification.send`, and `catalog.read` for order status, notification triggers, and CatalogService defaults lookup.
- Seed updates still go through `IdentitySeedService`, repository, and unit-of-work; no direct SQL or manual database mutation was added.

## Payment Migration
- PaymentService moved from `EnsureCreatedAsync` to `MigrateAsync`.
- Added a design-time factory for `PaymentDbContext`.
- Added an initial PaymentService migration that tolerates databases previously created through `EnsureCreated`:
  - `CREATE TABLE IF NOT EXISTS`
  - `ADD COLUMN IF NOT EXISTS` for `CustomerPhoneNumber`, `ReceiptId`, `SuccessNotificationStatus`, `SuccessNotificationAttemptedAt`, `SuccessNotificationError`, `LastOrchestrationAttemptedAt`, `LastOrchestrationError`

## External Read/Write Evidence
Result:
- SSH access to the deploy host was confirmed with password authentication.
- SepidarGateway `BankAccounts` was read with the `invoice-service` M2M token; `BankAccountID=5` was converted to the configured `bankAccount` business id and confirmed with `CurrencyRef=1`.
- The missing non-sensitive PaymentService keys were written to Consul under `nikplus/online-shop/prd/payment-service`.
- Full Consul readback for expected PaymentService config completed with `consul_missing=0`.
- Full Vault readback for expected PaymentService secrets completed with `vault_missing=0`.
- No new Vault secret was written because all required PaymentService secrets already existed and were non-empty.
- 2026-06-30 live runtime update: Consul was updated and read back for `PaymentSuccessNotification:WalletReceiptTemplateKey`, `PaymentSuccessNotification:CheckoutInvoiceTemplateKey`, `ServiceDiscovery:Services:Customer:*`, `NotificationSms:Templates:PaymentWalletReceiptRegistered`, and `NotificationSms:Templates:PaymentInvoiceRegistered`; Vault path `prd/payment-service` was merged with `CUSTOMER_BASE_URL` without printing or replacing existing secret values.

Operational note:
- Consul KV is complete for config loading. Consul service catalog on the deploy host did not list registered identity/order/invoice/notification services during this check, so runtime service resolution still depends on either proper service registration or the existing `*_BASE_URL` fallback variables.

## Verification
- `git diff origin/develop...HEAD -- PaymentService/PaymentService.Api/appsettings.json PaymentService/PaymentService.Api/.env PaymentService/PaymentService.Api/.env.example PaymentService/docker-compose.yml`
- `git diff origin/develop...HEAD -- IdentityService`
- `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build PaymentService/PaymentService.Infrastructure.Postgres/PaymentService.Infrastructure.Postgres.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build IdentityService/IdentityService.Application/IdentityService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- SSH deploy-host Consul/Vault readback: `consul_missing=0`, `vault_missing=0`

## Change Log
- 2026-06-27: Added production callback/receipt URL evidence and clarified SEP reporting portal versus merchant configuration.
- 2026-06-17: Added Phase 7 reconciliation report.
- 2026-06-17: Completed live Consul/Vault readback and registered the missing PaymentService Consul keys.

## Ownership
Product Engineering
