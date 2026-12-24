[English](./market-payment-profile-wallet-topup.md)

# جریان backend افزایش اعتبار کیف پول

## Purpose
این spec فاز 4 roadmap پرداخت/پروفایل مارکت را می‌بندد. هدف، اجرای افزایش اعتبار با همان rule پرداخت checkout است: ساخت سفارش/پیش‌فاکتور OrderService قبل از redirect، start/verify پرداخت در PaymentService، ثبت invoice در InvoiceService بر اساس همان سفارش، و سپس ثبت receipt در InvoiceService بر اساس فاکتور ثبت‌شده در برگشت موفق.

## Scope
- داخل scope: contract افزایش اعتبار، مبلغ و confirm، ساخت سفارش/پیش‌فاکتور top-up در OrderService، start پرداخت از PaymentService، result handling موجود invoice بر اساس سفارش و receipt بر اساس فاکتور ثبت‌شده، و evidence build.
- خارج از scope: پیامک موفقیت، تسویه واقعی حسابداری/کیف پول خارج از invoice/receipt، UI پروفایل، deploy خارجی، و mutation زنده SEP/Sepidar.

## Contracts
- endpoint کاربر در PaymentService: `POST /v1/api/Payment/WalletTopUps`.
- request کاربر فقط `topUpIntentId` اختیاری، `amount`، `confirmed`، `provider`، `returnUrl` و `callbackUrl` می‌گیرد.
- `confirmed = true` قبل از start پرداخت الزامی است.
- `amount` باید بین `1000` و `500_000_000_000` ریال باشد.
- PaymentService شماره verified کاربر را از claim `phone` می‌گیرد و customerId را از UI قبول نمی‌کند.
- PaymentService از طریق port `IOrderServiceClient.CreateWalletTopUpOrderAsync` سفارش/پیش‌فاکتور top-up را در OrderService می‌سازد یا reuse می‌کند.
- endpoint داخلی OrderService: `POST /v1/api/Order/WalletTopUps`.
- OrderService با `ICustomerResolver`، customer را از phone resolve می‌کند و با `IOrderRepository` سفارش را می‌سازد.
- آیتم افزایش اعتبار، stock، currency و sale type سفارش top-up از CatalogService و از طریق `ICatalogResolver.GetDefaultsAsync` resolve می‌شود؛ caller top-up و OrderService config به item/stock/delivery/address hard-code شده وابسته نیستند.
- بعد از ساخت order، PaymentService همان `StartPaymentCommand` را با `OrderId` اجرا می‌کند. بنابراین guard موجود `orderId + userId` برای جلوگیری از payment intent باز تکراری حفظ می‌شود و همان سفارش منبع ساخت invoice خواهد بود.
- verify موفق همان مسیر Phase 3 را استفاده می‌کند: payment به `Succeeded` می‌رود، order به `Confirmed` می‌رود، invoice در InvoiceService بر اساس سفارش/پیش‌فاکتور OrderService ساخته می‌شود، `InvoiceId` ثبت‌شده checkpoint می‌شود و سپس receipt با request جدا و بر اساس همان فاکتور ثبت می‌شود.
- verify ناموفق payment را `Failed` می‌کند و سفارش OrderService باقی می‌ماند؛ PaymentService فقط تلاش می‌کند status سفارش را `PaymentFailed` کند.

## Configuration
- OrderService برای افزایش اعتبار config اختصاصی آیتم/stock/currency/saleType ندارد.
- CatalogService endpoint `GET /v1/api/Defaults` باید `DefaultCurrencyId`، `DefaultStockId`، `DefaultSaleTypeId` و `DefaultWalletTopUpItemId` را از repositoryهای خودش resolve کند.
- PaymentService برای receipt همان تنظیم Phase 3 را لازم دارد: `ReceiptOrchestration:DefaultBankAccountId` یا `PAYMENT_RECEIPT_BANK_ACCOUNT_ID`.

## State Model
| Step | Owner | State |
| --- | --- | --- |
| confirm و validation مبلغ | PaymentService | بدون confirm، پرداخت شروع نمی‌شود |
| resolve customer | OrderService | customer از phone verified resolve می‌شود |
| ساخت order/proforma top-up | OrderService | سفارش/پیش‌فاکتور قبل از redirect وجود دارد و منبع ساخت invoice است |
| start payment | PaymentService | `Created` سپس `PendingVerification` |
| start تکراری | PaymentService | intent باز دوم برای همان order/user با `PaymentAlreadyInProgress` رد می‌شود |
| verify موفق | PaymentService | `Succeeded`، order `Confirmed`، invoice از روی سفارش/پیش‌فاکتور سپس receipt از روی فاکتور ثبت‌شده |
| verify ناموفق | PaymentService | `Failed`، سفارش برای audit باقی می‌ماند |

## Architecture Notes
- SQL مستقیم یا bypass دیتابیس اضافه نشده است.
- OrderService فقط از `IOrderRepository`، `ICustomerResolver` و `ICatalogResolver` استفاده می‌کند.
- CatalogService مقدار آیتم افزایش اعتبار را از repository آیتم‌ها resolve می‌کند و آیتم service sellable را ترجیح می‌دهد.
- PaymentService فقط از port موجود OrderService و repository/payment gateway موجود استفاده می‌کند؛ payload فاکتور باید از order/proforma مالک OrderService مشتق شود و رسید نباید بدون `InvoiceId` ثبت‌شده ساخته شود.
- contract top-up، customerId و جزئیات order-specific را از UI نمی‌گیرد؛ این جزئیات پشت resolverهای سرویس‌های مالک داده باقی می‌مانند.
- idempotency durable کامل برای top-up بعد از restart هنوز بدهی مسیر سریع است؛ در این فاز dedup درون‌حافظه‌ای با `topUpIntentId` و guard پایدار payment باز با `orderId + userId` وجود دارد.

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
- [گزارش تست backend افزایش اعتبار](./market-payment-profile-wallet-topup-test-report.fa.md)
- ارجاع کد: `PaymentController.StartWalletTopUp`، `StartWalletTopUpCommandHandler`، `OrderServiceClient.CreateWalletTopUpOrderAsync`، `OrderController.CreateWalletTopUp`، `CreateWalletTopUpOrderCommandHandler` و `GetDefaultsQueryHandler`.

## Troubleshooting
- `TopUpConfirmationRequired`: UI باید بعد از صفحه confirm درخواست start را با `confirmed = true` بفرستد.
- `PhoneNumberRequired`: token کاربر باید claim شماره verified را داشته باشد.
- `WalletTopUpCatalogDefaultsMissing`: CatalogService نتوانسته defaults لازم برای آیتم افزایش اعتبار، stock، currency یا sale type را resolve کند.
- receipt ساخته نشده: تنظیم حساب بانکی PaymentService را مثل Phase 3 بررسی کنید.

## Change Log
- 2026-06-29: وابستگی داده‌ای top-up صریح شد: invoice از روی سفارش/پیش‌فاکتور OrderService ساخته می‌شود و receipt بعد از ثبت invoice بر اساس همان فاکتور فراخوانی می‌شود.
- 2026-06-16: contract و evidence backend افزایش اعتبار فاز 4 اضافه شد.

## Ownership
Product Engineering
