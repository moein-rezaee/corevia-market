[English](./market-payment-profile-notification-reconciliation.md)

# پیامک موفقیت و reconciliation پرداخت مارکت

## Purpose
این spec فاز 6 roadmap پرداخت/پروفایل مارکت را می‌بندد. هدف، ارسال پیامک موفقیت فقط بعد از نقطه موفقیت قطعی و ثبت state لازم برای retry مسیرهای نیمه‌کامل invoice/receipt/notification است.

## Scope
- داخل scope: trigger پیامک موفقیت checkout و wallet top-up، state حداقلی receipt و notification روی Payment، retry از مسیر verify مجدد، و evidence build.
- خارج از scope: ارسال واقعی SMS در محیط مشتری، mutation زنده Consul/Vault، ساخت orchestration service مستقل، direct SQL، و reconciliation batch job زمان‌بندی‌شده.

## Contracts
- PaymentService بعد از verify موفق SEP، ابتدا payment را `Succeeded` می‌کند و سپس post-payment orchestration را ادامه می‌دهد.
- ترتیب قطعی شارژ کیف پول این است: verify موفق، ساخت Receipt مستقل، سپس ارسال SMS رسید.
- ترتیب قطعی خرید آنلاین این است: OrderService `Confirmed`، ساخت Receipt مستقل، ساخت Invoice از روی quotation، سپس ارسال SMS فاکتور.
- SMS رسید کیف پول قبل از وجود `ReceiptId` ارسال نمی‌شود؛ SMS فاکتور checkout قبل از وجود هم‌زمان `ReceiptId` و `InvoiceId` ارسال نمی‌شود.
- trigger SMS از port جدید `INotificationServiceClient` در PaymentService انجام می‌شود و adapter HTTP در Infrastructure قرار دارد.
- endpoint مقصد همان contract فعلی NotificationService است: `POST /v1/api/Notifications/Send`.
- شارژ کیف پول از `PaymentSuccessNotification:WalletReceiptTemplateKey` با کلید NotificationService یعنی `PaymentWalletReceiptRegistered` (`bodyId=206405`) استفاده می‌کند.
- خرید آنلاین از `PaymentSuccessNotification:CheckoutInvoiceTemplateKey` با کلید NotificationService یعنی `PaymentInvoiceRegistered` (`bodyId=180507`) استفاده می‌کند.
- پارامترهای template رشته‌های مرتب برای جایگذاری `{0}`، `{1}` و ... هستند. پارامترهای رسید کیف پول `amount` و `balance` refreshشده هستند. پارامترهای فاکتور checkout `customerName`، `invoiceId`، `amount`، `date` و `balance` refreshشده هستند.
- SMS فاکتور checkout مانده غیرصفر را به شکل `(بدهکار/بستانکار) مبلغ` می‌فرستد و واحد ریال همچنان در انتهای template فراپیامک می‌ماند.
- checkout پیامک رسید جداگانه نمی‌فرستد؛ شارژ کیف پول پیامک فاکتور نمی‌فرستد.
- شماره موبایل از claim verified کاربر هنگام start پرداخت روی Payment ذخیره می‌شود؛ UI customerId یا phone آزاد برای checkout نمی‌فرستد.
- برای wallet top-up همان شماره claim شده که در Phase 4 استفاده می‌شد در Payment ذخیره می‌شود.

## Reconciliation Policy
| Failure point | Stored state | Retry path | Payment result |
| --- | --- | --- | --- |
| invoice failure | `InvoiceId = Guid.Empty` و `LastOrchestrationError` | verify مجدد روی payment موفق، invoice را دوباره تلاش می‌کند | پرداخت موفق باقی می‌ماند |
| receipt failure | `ReceiptId = null` و `LastOrchestrationError` | verify مجدد قبل از هر SMS ساخت receipt را retry می‌کند | پرداخت موفق باقی می‌ماند |
| notification failure | `SuccessNotificationStatus = Failed` و `SuccessNotificationError` | verify مجدد بعد از receipt، SMS را دوباره تلاش می‌کند | پرداخت موفق باقی می‌ماند |
| missing phone | `SuccessNotificationStatus = Failed` و `SuccessNotificationError = PhoneNumberMissing` | با اصلاح identity/token در اجرای بعدی قابل پیگیری است | پرداخت موفق باقی می‌ماند |
| notification disabled | `SuccessNotificationStatus = NotRequired` | retry لازم نیست | پرداخت موفق باقی می‌ماند |

## State Model
- `Payment.ReceiptId` بعد از ساخت receipt ذخیره می‌شود تا verify تکراری receipt جدید نسازد.
- `Payment.SuccessNotificationStatus` یکی از `Pending`، `Sent`، `Failed` یا `NotRequired` است.
- `Payment.SuccessNotificationAttemptedAt` و `Payment.SuccessNotificationError` آخرین تلاش SMS را audit می‌کنند.
- `Payment.LastOrchestrationAttemptedAt` و `Payment.LastOrchestrationError` آخرین تلاش post-payment orchestration را audit می‌کنند.

## Architecture Notes
- SQL مستقیم یا bypass دیتابیس اضافه نشده است.
- PaymentService همچنان مالک lifecycle پرداخت است.
- ارتباط با NotificationService پشت port دامنه و adapter Infrastructure است.
- شکست NotificationService exception سطح پرداخت تولید نمی‌کند و فقط state failure را ذخیره می‌کند.
- schema change از مسیر EF model انجام شده است؛ دیتابیس‌های موجود که با `EnsureCreated` ساخته شده‌اند برای production باید در Phase 7 با migration/rollout استاندارد reconcile شوند، نه با SQL دستی.
- مقدار template واقعی و service discovery مشتری در Phase 7 با Consul/Vault reconcile می‌شود.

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
- [گزارش تست notification/reconciliation](./market-payment-profile-notification-reconciliation-test-report.fa.md)
- ارجاع کد: `VerifyPaymentCommandHandler`, `INotificationServiceClient`, `NotificationServiceClient`, `PaymentSuccessNotificationOptions`, `Payment.ReceiptId`, `Payment.SuccessNotificationStatus`.

## Troubleshooting
- `SuccessNotificationStatus = Failed`: `SuccessNotificationError` را بررسی کنید؛ خطای provider یا نبود template نباید پرداخت را fail کند.
- `ReceiptId = null`: تنظیم `ReceiptOrchestration:DefaultBankAccountId` و دسترسی InvoiceService را بررسی کنید.
- SMS ارسال نشد ولی پرداخت موفق است: `PaymentSuccessNotification:Enabled`، template runtime، خواندن مانده از CustomerService و claim `phone` را بررسی کنید.

## Change Log
- 2026-07-08: قالب مانده حساب SMS فاکتور checkout اصلاح شد تا وضعیت بدهکار/بستانکار قبل از مبلغ بیاید و PaymentService بعد از ثبت فاکتور مستقیم، پیش‌فاکتور سپیدار resolve‌شده را ببندد.
- 2026-06-30: SMS پرداخت بر اساس template رسید کیف پول (`206405`) و فاکتور checkout (`180507`) جدا شد و refresh read-only مانده حساب از CustomerService برای پارامترهای مرتب template ثبت شد.
- 2026-06-17: contract پیامک موفقیت و reconciliation فاز 6 اضافه شد.

## Ownership
Product Engineering
