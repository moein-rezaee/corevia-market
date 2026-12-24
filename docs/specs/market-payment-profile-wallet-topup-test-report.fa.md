[English](./market-payment-profile-wallet-topup-test-report.md)

# گزارش تست backend افزایش اعتبار

## Purpose
ثبت evidence اعتبارسنجی فاز 4 برای backend افزایش اعتبار کیف پول.

## Scope
- داخل scope: build verification برای PaymentService و OrderService که در فاز 4 تغییر کردند.
- خارج از scope: callback زنده درگاه، call خارجی به SEP/Sepidar، deploy و تست مرورگری end-to-end.

## Prerequisites
- تغییرات فاز 4 در working tree موجود باشد.
- assetهای NuGet قبلی در دسترس باشند؛ commandها با `--no-restore` اجرا شدند.

## Configuration
- commandهای build با `-maxcpucount:1`، `UseSharedCompilation=false` و `nodeReuse:false` اجرا شدند.
- credential خارجی provider استفاده نشد.

## Results
| Command | Result | Notes |
| --- | --- | --- |
| `dotnet build PaymentService/PaymentService.Application/PaymentService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build PaymentService/PaymentService.Infrastructure/PaymentService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build CatalogService/CatalogService.Application/CatalogService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | warningهای موجود nullability در `ValidateItemsQueryHandler` و `GetPricesPagedQueryValidator` |
| `dotnet build CatalogService/CatalogService.Api/CatalogService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | warning موجود nullability در `CheckoutValidationController` |
| `dotnet build OrderService/OrderService.Application/OrderService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build OrderService/OrderService.Infrastructure/OrderService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build OrderService/OrderService.Api/OrderService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |

## Acceptance Mapping
- مبلغ و confirm: `StartWalletTopUpCommandHandler` بدون confirm یا مبلغ خارج از محدوده start را رد می‌کند.
- سفارش OrderService: `CreateWalletTopUpOrderCommandHandler` با repository سفارش top-up را قبل از پرداخت می‌سازد.
- resolve catalog: آیتم افزایش اعتبار، stock، currency و sale type از `CatalogService` و `ICatalogResolver` resolve می‌شود و config دستی ندارد.
- invoice/receipt موفق: مسیر verify موجود Phase 3 برای order top-up هم اجرا می‌شود و invoice سپس receipt را جداگانه صدا می‌زند.
- شکست: verify ناموفق payment را `Failed` می‌کند و سفارش را حذف نمی‌کند.
- نبود وابستگی order-specific: UI فقط amount/confirm/provider/URLs می‌دهد؛ item/stock/currency/saleType از CatalogService و resolverهای مالک داده resolve می‌شود.
- قابلیت audit/notification: order، payment، invoice و receipt قابل audit هستند؛ SMS policy در Phase 6 نهایی می‌شود.

## Residual Risk
- idempotency durable کامل top-up بعد از restart هنوز در debt مسیر سریع باقی است.
- ایجاد زنده order/invoice/receipt به defaults معتبر CatalogService برای top-up و receipt bank account در runtime نیاز دارد.
- تست زنده SEP/Sepidar اجرا نشد چون mutation خارجی gate جدا دارد.

## Validation / Verification
- commandهای build در جدول Results پاس شدند.
- validation roadmap بعد از به‌روزرسانی phase اجرا می‌شود.

## Troubleshooting
- اگر build بدون خروجی گیر کرد، `dotnet build-server shutdown` اجرا شود و سپس با flagهای بخش Configuration دوباره اجرا شود.
- اگر `--no-restore` به دلیل نبود asset شکست خورد، restore فقط بعد از اطمینان از package source/network اجرا شود.

## Change Log
- 2026-06-16: گزارش verification فاز 4 اضافه شد.

## Ownership
Product Engineering
