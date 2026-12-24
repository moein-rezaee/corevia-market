[English](./acceptance.md)

# مشخصات Acceptance برای ConfigCenterExtension

## سناریو 1: رجیستر شدن
- Given راه‌اندازی سرویس
- When `AddConfigCenterExtension` فراخوانی شود
- Then همه وابستگی‌های لازم در DI موجود باشند

## سناریو 2: Validation
- Given نبود آدرس Consul
- When `AddConfigCenterExtensionWithValidation` فراخوانی شود
- Then startup با پیام خطای واضح fail شود

## سناریو 3: خواندن کلید تکی
- Given وجود key در Consul KV
- When `GetValueAsync(key)` اجرا شود
- Then مقدار متنی برگردد

## سناریو 4: خواندن بر اساس prefix
- Given وجود چند کلید زیر یک prefix
- When `GetByPrefixAsync(prefix)` اجرا شود
- Then map دیکدشده key/value برگردد

## آخرین به‌روزرسانی
- 2026-04-07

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