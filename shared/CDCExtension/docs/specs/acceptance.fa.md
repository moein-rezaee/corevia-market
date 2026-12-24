[English](./acceptance.md)

# مشخصات Acceptance برای CDCExtension

## سناریو 1: ثبت سرویس
- Given پیکربندی معتبر وجود داشته باشد
- When متد ثبت اکستنشن اجرا شود
- Then سرویس‌های موردنیاز از DI قابل resolve باشند

## سناریو 2: رفتار زمان اجرا
- Given اکستنشن پیکربندی شده باشد
- When مصرف‌کننده از قرارداد اکستنشن استفاده کند
- Then رفتار مطابق مسئولیت‌های مستندشده اکستنشن باشد

## سناریو 3: رفتار خطا
- Given پیکربندی بحرانی ناقص یا نامعتبر باشد
- When اکستنشن initialize شود
- Then خطا به‌صورت صریح و قابل اقدام برگردد

## سناریو 4: bootstrap خودکار SQL Server CDC
- Given مقدار `CDC:AutoEnableCDC=true` باشد و CDC دیتابیس SQL Server فعلی غیرفعال باشد
- When reader مربوط به SQL Server CDC فرآیند setup را شروع کند
- Then در صورت داشتن مجوز، mapping نامعتبر owner مربوط به `dbo` یا owner غیرقابل resolve دیتابیس را اصلاح کند و CDC را برای دیتابیس و جدول‌های source که mapping شده‌اند فعال کند
- And اگر اصلاح مالکیت یا setup مربوط به CDC مجاز نباشد، نتیجه setup خطای صریح برگرداند
- And اگر service-control مربوط به SQL Server Agent پشتیبانی نشود اما `sys.sp_cdc_start_job` موفق شود یا اعلام کند capture job از قبل در حال اجراست، warning مربوط به failure در Agent ثبت نشود
- And اگر هم شروع capture job و هم شروع Agent از مسیر service-control شکست بخورد، reader هشدار صریحی ثبت کند که CDC capture ممکن است خودکار جلو نرود

## سناریو 5: Change Tracking روی SQL Server Express
- Given حالت provider برابر `ChangeTracking` روی SQL Server Express باشد
- When reader وضعیت tracking دیتابیس فعلی را بررسی یا آن را فعال کند
- Then از `sys.change_tracking_databases` با `DB_ID()` فعلی استفاده کند و بدون خطای ستون نامعتبر ادامه دهد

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
