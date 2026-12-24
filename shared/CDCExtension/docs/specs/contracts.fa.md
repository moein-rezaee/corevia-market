[English](./contracts.md)

# مشخصات Contracts برای CDCExtension

## قرارداد عمومی
- متد extension مربوط به dependency injection و abstractionهای خروجی، سطح قرارداد عمومی این اکستنشن هستند.

## قرارداد رفتاری
- رفتار اکستنشن باید backward compatible بماند مگر اینکه به‌صورت صریح نسخه‌دهی شود.
- اعتبارسنجی provider/configuration باید سریع و با خطای شفاف انجام شود.
- وقتی `CDC:AutoEnableCDC=true` باشد، reader مربوط به SQL Server باید در startup سرویس CDC را برای دیتابیس فعلی و جدول‌های source که mapping شده‌اند فعال کند.
- قبل از فعال‌سازی CDC در سطح دیتابیس، اگر mapping مالک `dbo` نامعتبر باشد یا owner دیتابیس به login قابل resolve وصل نباشد، reader باید در صورت داشتن مجوز، مالکیت دیتابیس فعلی را به login جاری اصلاح کند.
- وقتی `CDC:AutoEnableCDC=true` باشد، reader مربوط به SQL Server باید قبل از تکیه بر APIهای service-control مربوط به SQL Server Agent، ابتدا capture job مربوط به CDC را با `sys.sp_cdc_start_job` شروع کند.
- اگر service-control مربوط به SQL Server Agent پشتیبانی نشود یا در دسترس نباشد اما capture job مربوط به CDC شروع شود یا از قبل در حال اجرا باشد، reader نباید warning گمراه‌کننده درباره failure مربوط به Agent ثبت کند.
- اگر اصلاح مالکیت یا فعال‌سازی CDC مجاز نباشد، اکستنشن باید setup failure صریح با خطای SQL Server برگرداند و خطای polling را مخفی نکند.
- در حالت provider برابر `ChangeTracking`، وضعیت فعال‌بودن دیتابیس باید برای `DB_ID()` فعلی از `sys.change_tracking_databases` خوانده شود و reader نباید به ستون ناموجود `sys.databases.is_change_tracking_on` وابسته باشد.

## قرارداد سازگاری
- باید با سرویس‌های مصرف‌کننده‌ای که از API عمومی فعلی استفاده می‌کنند سازگار بماند.
- تغییرات breaking نیازمند version bump و به‌روزرسانی changelog/spec است.

## آخرین به‌روزرسانی
- 2026-08-25

## Purpose

هدف اصلی و کاربرد این بخش یا ماژول.
## Scope

محدوده و بازه تاثیر این بخش.
## Prerequisites

پیش‌نیازهای لازم برای استفاده یا اجرای این بخش.
## Configuration

راهنمای تنظیمات و پیکربندی.
## Run / Usage

راهنمای اجرا و نحوه استفاده.
## Validation / Verification

فرآیند اعتبارسنجی و تصدیق.
## Troubleshooting

راهنمای حل مشکلات عام.
## Change Log

سابقه تغییرات و نسخه‌های این بخش.
## Ownership

مسئول و نگهداری.
