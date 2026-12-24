[English](./changelog.md)

# تاریخچه تغییرات CacheService

## 2026-06-18
- `ICacheService.TrySetAsync<T>` به‌عنوان قرارداد atomic create-if-absent اضافه شد.
- semantics در Redis provider با `SET NX` و TTL پیاده‌سازی شد.
- parity برای Memory provider جهت local/test اضافه شد و مستند شد که تضمین runtime توزیع‌شده نیازمند Redis است.
- metadata نسخه package/runtime اکستنشن Cache به `1.1.0` bump شد.

## 2026-09-06
- هماهنگ‌سازی single-flight درون پردازه‌ای برای دریافت هم‌زمان snapshot اضافه شد تا هنگام خالی بودن کش، درخواست تکراری به سرویس بالادستی ارسال نشود.
- لغو هر مصرف‌کننده مستقل باقی ماند و دریافت مشترک برای مصرف‌کننده‌های دیگر ادامه پیدا می‌کند.

## 1.0.0 - 2026-04-08
- baseline سطح spec و حاکمیت مستندسازی برای اکستنشن ایجاد شد.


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
