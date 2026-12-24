[English](./acceptance.md)

# مشخصات Acceptance برای SecretStoreExtension

## سناریو 1: رجیستر شدن
- Given راه‌اندازی سرویس
- When `AddSecretStoreExtension` فراخوانی شود
- Then همه وابستگی‌های لازم در DI موجود باشند

## سناریو 2: Validation
- Given نبود آدرس Vault
- When `AddSecretStoreExtensionWithValidation` فراخوانی شود
- Then startup با پیام خطای واضح fail شود

## سناریو 3: خواندن سکرت
- Given وجود مسیر Vault KV v2
- When `GetSecretsAsync(path)` اجرا شود
- Then مقادیر به‌صورت dictionary برگردد

## سناریو 4: توسعه‌پذیری پروایدر
- Given اضافه شدن پروایدر جدید
- When پروایدر رجیستر شود
- Then factory بدون تغییر `ISecretStoreService` بتواند آن را resolve کند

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