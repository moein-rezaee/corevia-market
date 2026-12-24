[English](./market-payment-profile-runtime-reconciliation.md)

# گزارش reconciliation runtime پرداخت/پروفایل مارکت

## Purpose
این گزارش evidence فاز 7 roadmap پرداخت/پروفایل مارکت است: diff تنظیمات runtime، cleanup فایل‌های local، alignment seed data ایدنتیتی، migration دیتابیس PaymentService و mapping لازم Consul/Vault قبل از merge request.

## Source Diff Summary
- تغییرات runtime نسبت به `develop` برای PaymentService شامل `SepGateway:BaseUrl`، `ServiceDiscovery:Services:Notification`، `ServiceDiscovery:Services:Catalog`، `PaymentSuccessNotification` و `ReceiptOrchestration:DefaultBankAccountId` است.
- تغییرات seed ایدنتیتی شامل signup مشتری فعلی، verify پرداخت، و scopeهای M2M لازم برای PaymentService است.
- تغییرات schema پرداخت شامل ستون‌های receipt و notification/reconciliation state روی جدول `Payments` است.

## Local Source Cleanup
- `PaymentService.Api/appsettings.json` فقط defaultهای غیرحساس و نمونه ساختار config را نگه می‌دارد.
- `PaymentService.Api/.env` و `.env.example` در سورس tracked هستند ولی مقدار runtime واقعی ندارند.
- secret خام، Vault token، Consul token، password، terminal credential یا مقدار حساب بانکی سپیدار در سورس ثبت نشده است.
- اگر سرویس بدون Consul/Vault اجرا شود، appsettings و environment محلی می‌توانند مقدارهای لازم را در runtime تزریق کنند.
- اگر سرویس با Consul/Vault اجرا شود، `AddConfigLoaderExtension()` بعد از `AddJsonFile()` و `AddEnvironmentVariables()` اجرا می‌شود و مقادیر centralized را با `AddInMemoryCollection()` در اولویت بالاتر `IConfiguration` قرار می‌دهد.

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

Required update command shape on deploy host, without tokens in source:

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

این فاز secret جدیدی با مقدار مشخص از سورس استخراج نکرد. مقدارهای موجود باید در Vault باقی بمانند و readback شوند؛ مقدار حساب بانکی receipt و URLهای callback/receipt پرداخت در repo مقدار concrete ندارند و باید از runtime معتبر مشتری تامین شوند.

Production URL evidence:
- `SEP_CALLBACK_URL` باید در Vault با مقدار `https://nikplusco.ir/v1/api/Payment/Callback/Sep` تنظیم شود.
- `PAYMENT_RECEIPT_URL` باید در Vault با مقدار `https://nikplusco.ir/checkout/result` تنظیم شود.
- مستند SEP آدرس `https://report.sep.ir/` را برای گزارش تراکنش‌ها معرفی می‌کند، نه به عنوان محل قطعی تنظیم `RedirectUrl`. ثبت یا تغییر دامنه/IP پذیرنده باید از مسیر عملیاتی SEP/PSP/بانک عامل انجام شود.
- الزامات شاپرک require می‌کند دامنه و IP پذیرنده نزد PSP مشخص باشد و تغییرات آن اعلام شود؛ بنابراین تغییر دامنه callback بدون هماهنگی PSP مجاز نیست.

## Identity Seed Alignment
- `Customer.Me.Customer.Post` برای signup فعلی کاربر اضافه شد و به role `Customer` و scope `customer.self` map شد.
- `Payment.Verify` به scope `payment.self` map شد تا مسیر برگشت/verify پرداخت کاربر با policy فعلی سازگار باشد.
- client scopeهای M2M برای `payment-service` با `order.write`، `notification.send` و `catalog.read` کامل شد تا update وضعیت سفارش، trigger notification و خواندن defaultهای CatalogService از نظر seed پوشش داشته باشد.
- مسیر update seed همچنان `IdentitySeedService`، repository و unit-of-work است؛ SQL مستقیم یا mutation دستی دیتابیس اضافه نشده است.

## Payment Migration
- PaymentService از `EnsureCreatedAsync` به `MigrateAsync` منتقل شد.
- design-time factory برای `PaymentDbContext` اضافه شد.
- migration اولیه PaymentService اضافه شد و برای دیتابیس‌های قبلی که با `EnsureCreated` جدول `Payments` داشته‌اند مقاوم است:
  - `CREATE TABLE IF NOT EXISTS`
  - `ADD COLUMN IF NOT EXISTS` برای `CustomerPhoneNumber`, `ReceiptId`, `SuccessNotificationStatus`, `SuccessNotificationAttemptedAt`, `SuccessNotificationError`, `LastOrchestrationAttemptedAt`, `LastOrchestrationError`

## External Read/Write Evidence
Result:
- SSH access to the deploy host was confirmed with password authentication.
- SepidarGateway `BankAccounts` با token سرویس `invoice-service` خوانده شد؛ `BankAccountID=5` به business id حساب بانکی فعلی تبدیل و `CurrencyRef=1` آن تایید شد.
- The missing non-sensitive PaymentService keys were written to Consul under `nikplus/online-shop/prd/payment-service`.
- Full Consul readback for expected PaymentService config completed with `consul_missing=0`.
- Full Vault readback for expected PaymentService secrets completed with `vault_missing=0`.
- No new Vault secret was written because all required PaymentService secrets already existed and were non-empty.
- به‌روزرسانی runtime زنده در 2026-06-30: Consul برای `PaymentSuccessNotification:WalletReceiptTemplateKey`، `PaymentSuccessNotification:CheckoutInvoiceTemplateKey`، `ServiceDiscovery:Services:Customer:*`، `NotificationSms:Templates:PaymentWalletReceiptRegistered` و `NotificationSms:Templates:PaymentInvoiceRegistered` به‌روزرسانی و readback شد؛ مسیر Vault `prd/payment-service` با `CUSTOMER_BASE_URL` merge شد، بدون چاپ یا جایگزینی مقدار secretهای موجود.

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
- 2026-06-27: evidence مربوط به URLهای production callback/receipt و مرزبندی report portal SEP با تنظیمات پذیرنده اضافه شد.
- 2026-06-17: گزارش reconciliation فاز 7 اضافه شد.
- 2026-06-17: Consul/Vault live readback تکمیل شد و کلیدهای missing PaymentService در Consul ثبت شدند.

## Ownership
Product Engineering
