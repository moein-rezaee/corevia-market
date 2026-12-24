[English](./overview.md)

# مشخصات Overview برای ConfigLoaderExtension

## هدف
تعریف یک اکستنشن shared برای bootstrap زمان اجرا که مقادیر config و secret متمرکز را قبل از bind شدن optionها وارد IConfiguration کند.

## محدوده
- load کردن مقادیر bootstrap فایل `.env` سرویس قبل از ساخت `WebApplicationBuilder`، شامل مقادیر کنار executable در پکیج‌های native وقتی working directory سرویس manager متفاوت است.
- خواندن درخت کانفیگ اختصاصی سرویس از ConfigCenterExtension با `CONFIG_CENTER_PREFIX`.
- خواندن map سکرت اختصاصی سرویس از SecretStoreExtension با `SECRET_STORE_PATH`.
- تبدیل کلیدهای kebab-case به فرمت کلیدهای بخش‌بندی‌شده .NET.
- حفظ fallback مستقل appsettings/environment وقتی prefix/pathهای bootstrap omit شده باشند.
- seed و مصرف snapshot محلی provider با `COREVIA_RUNTIME_CACHE_PATH` برای recovery بعد از restart یا قطعی.
- refresh snapshot کامل در بازه hosted پنج‌دقیقه‌ای پس از برگشت هر دو provider.

## خارج از محدوده
- منطق API اختصاصی providerها (در اکستنشن providerها انجام می‌شود).
- فرآیندهای چرخش سکرت.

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
