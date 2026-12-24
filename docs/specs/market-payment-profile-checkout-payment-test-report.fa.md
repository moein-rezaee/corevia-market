[English](./market-payment-profile-checkout-payment-test-report.md)

# گزارش تست backend پرداخت checkout

## Purpose
ثبت evidence اعتبارسنجی فاز 3 برای backend پرداخت checkout مارکت.

## Scope
- داخل scope: build verification برای پروژه‌های BasketService و PaymentService که در فاز 3 تغییر کردند.
- خارج از scope: callback زنده درگاه، call خارجی به SEP/Sepidar، deploy، و verification مرورگری end-to-end.

## Prerequisites
- تغییرات پیاده‌سازی Phase 3 در working tree موجود باشد.
- assetهای NuGet قبلی در دسترس باشند؛ commandها با `--no-restore` اجرا شدند.

## Configuration
- commandهای build از `-maxcpucount:1`، `UseSharedCompilation=false` و `nodeReuse:false` استفاده می‌کنند تا lockهای stale مربوط به MSBuild server اثر نگذارند.
- credential خارجی provider استفاده نشد.

## Run / Usage
- commandهای جدول Results از root repo `corevia-market` اجرا شوند.

## Results
| Command | Result | Notes |
| --- | --- | --- |
| `dotnet build PaymentService/PaymentService.Application/PaymentService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build BasketService/BasketService.Application/BasketService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 1 warning موجود در `ApplyCouponCommandHandler.cs` |
| `dotnet build PaymentService/PaymentService.Infrastructure/PaymentService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build BasketService/BasketService.Api/BasketService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | warning موجود nullability در Basket DB initializer و warning موجود shared Logging |

## Acceptance Mapping
- موفقیت قابل retry/audit: `Payment.InvoiceId` تکمیل فاکتور را نگه می‌دارد، ساخت رسید به‌عنوان request جدا به InvoiceService لاگ می‌شود، و gateway intent باز تکراری مسدود است.
- شکست قابل retry/audit: verify ناموفق، `Failed` را ذخیره می‌کند و روی سفارش موجود برای `PaymentFailed` تلاش می‌کند.
- جلوگیری از duplicate چنددستگاهی: BasketService lock سبد را حفظ می‌کند و PaymentService intent باز تکراری برای `orderId + userId` را مسدود می‌کند.
- اثر صفر دکاپست: delivery method `CodPost` فعال است و `BaseCost = 0` دارد.

## Residual Risk
- ساخت زنده receipt به مقدار معتبر `ReceiptOrchestration:DefaultBankAccountId` در پیکربندی runtime PaymentService نیاز دارد.
- retry پایدار رسید قبل از افزودن checkpoint پایدار، به مسیر رسمی schema/migration در PaymentService نیاز دارد.
- verification زنده قرارداد SEP/Sepidar در این فاز اجرا نشد چون gateهای mutation/deploy خارجی جدا باقی می‌مانند.

## Validation / Verification
- commandهای build در جدول Results پاس شدند.
- `corevia-standards/bin/corevia-run validate --pattern roadmap.create-or-update --values corevia-market/.corevia/operations/market-payment-profile-roadmap.values.yaml` پاس شد.
- `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-roadmap-phase.values.yaml` اکنون Phase 4 را به‌عنوان اولین فاز باز گزارش می‌کند.

## Troubleshooting
- اگر build بدون خروجی گیر کرد، `dotnet build-server shutdown` اجرا شود و سپس با flagهای بخش Configuration دوباره اجرا شود.
- اگر `--no-restore` به دلیل نبود asset شکست خورد، restore فقط بعد از اطمینان از دسترسی package source/network اجرا شود.

## Change Log
- 2026-06-16: گزارش verification فاز 3 اضافه شد.

## Ownership
Product Engineering
