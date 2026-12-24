[English](./contracts.md)

# مشخصات Contracts برای ConfigCenterExtension

## قراردادهای ثبت عمومی
- `AddConfigCenterExtension(IConfiguration)`
- `AddConfigCenterExtensionWithValidation(IConfiguration)`

## قراردادهای Port
- `IConfigCenterService`
  - `GetValueAsync(key)`
  - `GetByPrefixAsync(prefix)`
- `IConfigProviderFactory`
  - `GetDefault()`
  - `Get(providerName)`
  - `GetAll()`
- `IConfigProvider`
  - همان متدهای key/prefix

## قراردادهای خطا
- در حالت validation، نبود آدرس Consul باید `InvalidOperationException` واضح بدهد.
- نبود key/prefix باید خروجی null یا دیکشنری خالی بدهد.

## قرارداد پروایدر
- نام پروایدرها case-insensitive هستند.
- پروایدر اولیه: `Consul`.
- پروایدر جدید باید بدون تغییر قرارداد مصرف سرویس اضافه شود.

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