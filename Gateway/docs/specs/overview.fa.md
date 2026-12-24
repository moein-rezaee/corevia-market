# نمای کلی مهاجرت Runtime در Gateway

[English](./overview.md) | [فارسی](./overview.fa.md)

## دامنه
- سرویس: `Gateway`
- پورت پیش‌فرض: `5280`
- پیشوند API: `v1/api`
- هدف مهاجرت Runtime: انتقال کانفیگ به Consul، انتقال Secrets به Vault و Merge در Startup با `AddConfigLoaderExtension(...)`

## مسئولیت‌ها
- تجمیع و مسیردهی یکپارچه API برای سرویس‌های پایین‌دستی
- نگهداری تنظیمات JWT و Swagger aggregation به‌صورت قابل تامین از Providerهای متمرکز
- حفظ startup پایدار با fallback غیرحساس در زمان اختلال موقت Providerها

## وابستگی‌های Runtime
- Ocelot route fragments
- Config loader (`ConfigLoaderExtension`)
- Consul (`ConfigCenterExtension`)
- Vault (`SecretStoreExtension`)

## ناوردای مهاجرت
- `AddConfigLoaderExtension(...)` قبل از registrationهای وابسته به کانفیگ اجرا می‌شود.
- `appsettings.json` فقط fallback غیرحساس را نگه می‌دارد.
- `.env` فقط کلیدهای bootstrap/provider و مقادیر غیرحساس runtime را نگه می‌دارد.

## آخرین به‌روزرسانی
- 2026-04-09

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