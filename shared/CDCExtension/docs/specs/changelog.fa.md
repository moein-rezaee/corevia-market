[English](./changelog.md)

# تاریخچه تغییرات CDCExtension

## 1.0.4 - 2026-08-25
- تشخیص فعال‌بودن SQL Server Change Tracking اکنون از `sys.change_tracking_databases` برای دیتابیس فعلی استفاده می‌کند تا Catalog روی SQL Server Express با خطای ستون نامعتبر متوقف نشود.

## 1.0.2 - 2026-07-03
- bootstrap مربوط به SQL Server CDC اکنون قبل از شروع SQL Server Agent از مسیر service-control، ابتدا `sys.sp_cdc_start_job` را اجرا می‌کند تا وقتی job مستقیم شروع می‌شود یا از قبل در حال اجراست، warning گمراه‌کننده درباره Agent ثبت نشود.

## 1.0.1 - 2026-06-15
- رفتار `AutoEnableCDC` اکنون قبل از فعال‌سازی CDC در سطح دیتابیس، در صورت داشتن مجوز، mapping نامعتبر مالک `dbo` در SQL Server را اصلاح می‌کند.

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
