[English](./contracts.md)

# مشخصات Contracts برای SecretStoreExtension

## قراردادهای ثبت عمومی
- `AddSecretStoreExtension(IConfiguration)`
- `AddSecretStoreExtensionWithValidation(IConfiguration)`

## قراردادهای Port
- `ISecretStoreService`
  - `GetSecretAsync(path, key)`
  - `GetSecretsAsync(path)`
  - `SetSecretsAsync(path, secrets)`
- `ISecretProviderFactory`
  - `GetDefault()`
  - `Get(providerName)`
  - `GetAll()`
- `ISecretProvider`
  - همان متدهای سطح provider

## قراردادهای خطا
- در حالت validation، نبود آدرس Vault باید `InvalidOperationException` واضح بدهد.
- نبود key/path باید خروجی null یا دیکشنری خالی بدهد.

## قرارداد پروایدر
- نام پروایدرها case-insensitive هستند.
- پروایدر اولیه: `Vault`.
- پروایدر جدید باید بدون تغییر قرارداد مصرف سرویس اضافه شود.
- برای mount در SecretStore، کلید محیطی `VAULT_MOUNT` به‌عنوان bootstrap ترجیحی پشتیبانی می‌شود.
- `SecretStore:MountPath` و `SecretStore:Vault:Mount` فقط fallbackهای محلی سازگار با گذشته هستند.
- اگر `VAULT_MOUNT` وجود داشته باشد، بر مقادیر appsettings/config اولویت دارد.

## آخرین به‌روزرسانی
- 2026-05-02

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
