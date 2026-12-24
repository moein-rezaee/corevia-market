[English](./acceptance.md)

# مشخصات Acceptance برای Logging

## سناریو 1: ثبت سرویس
- Given پیکربندی معتبر وجود داشته باشد
- When متد ثبت اکستنشن اجرا شود
- Then سرویس‌های موردنیاز از DI قابل resolve باشند

## سناریو 2: رفتار زمان اجرا
- Given اکستنشن پیکربندی شده باشد
- When مصرف‌کننده از قرارداد اکستنشن استفاده کند
- Then رفتار مطابق مسئولیت‌های مستندشده اکستنشن باشد

## سناریو 2A: فایل‌لاگ native service
- Given مقدار `COREVIA_LOG_DIR` به یک مسیر قابل نوشتن برای لاگ سرویس اشاره کند
- When `AddLoggingExtension()` providerهای logging را ثبت کند
- Then لاگ‌های سرویس به `<COREVIA_LOG_DIR>/service.log` append شوند
- And ابزارهای پشتیبانی بتوانند هنگام اجرای سرویس همان فایل را بخوانند

## سناریو ۲B: محدودیت حجم فایل‌لاگ
- Given سرویس بیش از ۵۰ مگابایت لاگ بنویسد و متغیر override تنظیم نشده باشد
- When خط بعدی لاگ نوشته شود
- Then `service.log` rotate شود
- And archive پیش‌فرض نگه‌داری نشود

## سناریو ۲C: فایل بزرگ موجود
- اگر قبل از startup فایل `service.log` از limit مؤثر بزرگ‌تر باشد
- هنگام initialize شدن provider باید همان لحظه حذف یا rotate شود

## سناریو ۴: فیلتر نویز Production
- Given محیط میزبان Production است
- When اکستنشن logging ثبت می‌شود
- Then eventهای framework، Entity Framework، HTTP client و Ocelot زیر سطح Warning فیلتر می‌شوند
- And Informationهای برنامه فعال می‌مانند

## سناریو 3: رفتار خطا
- Given پیکربندی بحرانی ناقص یا نامعتبر باشد
- When اکستنشن initialize شود
- Then خطا به‌صورت صریح و قابل اقدام برگردد

## آخرین به‌روزرسانی
- 2026-06-17

- 2026-08-05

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
