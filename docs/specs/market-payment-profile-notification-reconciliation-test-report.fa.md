[English](./market-payment-profile-notification-reconciliation-test-report.md)

# گزارش تست notification/reconciliation پرداخت

## Purpose
ثبت evidence اعتبارسنجی فاز 6 برای پیامک موفقیت و retry/reconciliation پرداخت‌های نیمه‌کامل.

## Scope
- داخل scope: build verification برای PaymentService و NotificationService و source review مسیر trigger.
- خارج از scope: ارسال واقعی SMS، callback زنده SEP، call زنده Sepidar، deploy و mutation خارجی.

## Prerequisites
- تغییرات فاز 6 در working tree موجود باشد.
- assetهای NuGet قبلی در دسترس باشند؛ commandها با `--no-restore` اجرا شدند.

## Configuration
- commandهای build با `-maxcpucount:1`، `UseSharedCompilation=false` و `nodeReuse:false` اجرا شدند.
- credential خارجی provider استفاده نشد.
- direct SQL یا mutation دستی دیتابیس انجام نشد.

## Results
| Command | Result | Notes |
| --- | --- | --- |
| `dotnet build PaymentService/PaymentService.Domain/PaymentService.Domain.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build PaymentService/PaymentService.Application/PaymentService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build PaymentService/PaymentService.Infrastructure.Postgres/PaymentService.Infrastructure.Postgres.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build PaymentService/PaymentService.Infrastructure/PaymentService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | warning موجود `ConsoleLoggerOptions.IncludeScopes` در shared Logging |
| `dotnet build NotificationService/NotificationService.Application/NotificationService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | 0 warning، 0 error |
| `dotnet build NotificationService/NotificationService.Api/NotificationService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal` | Pass | warning موجود unused field در shared PushNotificationExtension |

## Acceptance Mapping
- SMS بعد از موفقیت قطعی: `VerifyPaymentCommandHandler` فقط بعد از verify موفق، order confirmed، invoice و receipt ذخیره‌شده SMS را trigger می‌کند.
- failure پیامک پرداخت را fail نمی‌کند: `NotificationServiceClient` failure را به `NotificationSendResult(false, ...)` تبدیل می‌کند و handler فقط `SuccessNotificationStatus = Failed` ذخیره می‌کند.
- retry receipt failure: تا وقتی `ReceiptId` خالی باشد، verify مجدد روی payment موفق دوباره receipt را تلاش می‌کند.
- retry notification failure: تا وقتی notification `Sent` نشده و receipt وجود دارد، verify مجدد SMS را دوباره تلاش می‌کند.
- عدم duplicate receipt: بعد از ذخیره `ReceiptId`، verify مجدد receipt جدید نمی‌سازد.
- معماری: ارتباط NotificationService پشت port و adapter است؛ SQL مستقیم یا bypass repository اضافه نشده است.

## Residual Risk
- ارسال واقعی SMS به template معتبر runtime وابسته است و در این فاز mutation خارجی انجام نشد.
- دیتابیس‌های موجود PaymentService برای فیلدهای جدید state به rollout/migration استاندارد نیاز دارند؛ SQL دستی انجام نشد و این مورد باید در Phase 7 reconciliation پوشش داده شود.
- reconciliation فعلی با verify مجدد انجام می‌شود؛ batch job زمان‌بندی‌شده در scope این فاز نبود.

## Validation / Verification
- همه commandهای جدول Results پاس شدند.
- source review تایید کرد SMS قبل از receipt ارسال نمی‌شود و failure آن exception پرداخت موفق نمی‌سازد.

## Change Log
- 2026-06-17: گزارش verification فاز 6 اضافه شد.

## Ownership
Product Engineering
