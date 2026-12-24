[English](./overview.md) | [فارسی](./overview.fa.md)

# نمای کلی مهاجرت Runtime در SepidarGateway

## محدوده
- سرویس: `SepidarGateway`
- پورت پیش‌فرض: `5090`
- پیشوند API: `v1/api`
- هدف مهاجرت Runtime: کانفیگ متمرکز در Consul، سکرت متمرکز در Vault، و ادغام bootstrap با `AddConfigLoaderExtension(...)`

## مسئولیت‌ها
- ارائه endpointهای ثبت دستگاه/ورود سپیدار و پروکسی امن مسیرهای بالادستی.
- نگه‌داشت تنظیمات JWT و یکپارچه‌سازی سپیدار از طریق providerهای متمرکز.
- حفظ قابلیت startup با fallback تنظیمات غیرحساس هنگام اختلال موقت providerها.
- نگه‌داشت curl بازسازی‌شده downstream فقط در سطح Debug و mask کردن Authorization پیش از format کردن.

## وابستگی‌های Runtime
- پیکربندی مسیرهای Ocelot
- Config loader (`ConfigLoaderExtension`)
- Consul (`ConfigCenterExtension`)
- Vault (`SecretStoreExtension`)

## ناورداهای مهاجرت
- `AddConfigLoaderExtension(...)` قبل از registrationهای وابسته به تنظیمات اجرا می‌شود.
- `appsettings.json` مقادیر fallback غیرحساس را نگه می‌دارد.
- فایل `.env` فقط مقادیر bootstrap/provider و نسخه سرویس را نگه می‌دارد.

## آخرین به‌روزرسانی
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
