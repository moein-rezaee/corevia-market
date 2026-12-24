[English](./README.md)

# CDCExtension (فارسی)

## Purpose
این اکستنشن قابلیت‌های shared برای Change Data Capture (CDC) و زیرساخت polling را برای سرویس‌های مصرف‌کننده فراهم می‌کند.

## Scope
- abstractionها و قراردادهای پایه CDC
- سرویس hosted برای polling و ساختار mapping جدول/موجودیت
- سازگاری با EventBus برای تحویل رویدادهای یکپارچه‌سازی

## Prerequisites
- login اتصال SQL Server باید برای اصلاح مالکیت دیتابیس و فعال‌سازی CDC هنگام `CDC:AutoEnableCDC=true` مجوز کافی داشته باشد.
- تنظیمات اتصال و polling در سرویس مصرف‌کننده پیکربندی شده باشد.

## Configuration
- سرویس مصرف‌کننده گزینه‌های CDC را از پیکربندی runtime خود تامین می‌کند.
- مقادیر حساس باید از طریق environment variables تامین شوند.

## Run / Usage
- اکستنشن را از طریق نقطه ورودی `DependencyInjection` ثبت کنید.
- mappingها و بازه polling را در سرویس مصرف‌کننده تنظیم کنید.

## Validation / Verification
- بررسی کنید polling بدون خطا شروع شود و تغییرات CDC خوانده شوند.
- بررسی کنید رویدادهای یکپارچه‌سازی طبق انتظار منتشر/مصرف شوند.

## Troubleshooting
- فعال بودن CDC و وجود capture instance را بررسی کنید.
- اکستنشن قبل از تلاش برای APIهای service-control مربوط به SQL Server Agent، capture job مربوط به CDC را مستقیم start می‌کند؛ شکست service-control فقط زمانی اقدام‌پذیر است که capture job start نشود یا در حالت running تشخیص داده نشود.
- اگر setup با خطای SQL Server 15517 شکست خورد، بررسی کنید login سرویس بتواند اصلاح مالکیت دیتابیس و setup مربوط به CDC را اجرا کند.
- اتصال، سطح دسترسی و مقادیر polling interval را کنترل کنید.

## Change Log
- 2026-07-03: شروع مستقیم capture jobهای SQL Server CDC قبل از fallback به service-control مربوط به SQL Server Agent اضافه شد تا warningهای گمراه‌کننده Agent ثبت نشوند.
- 2026-06-15: اصلاح خودکار مالکیت نامعتبر `dbo` در SQL Server قبل از فعال‌سازی CDC دیتابیس اضافه شد.
- 2026-04-08: baseline استاندارد مستندات و spec برای این اکستنشن اضافه شد.

## Ownership
- Platform Engineering
