# اسکریپت‌های Push Notification (نیک‌پلاس)

[English](./README.md) | [فارسی](./README.fa.md)

این پوشه برای تست و عیب‌یابی Push Notification روی سرویس `NotificationService` است.

## فایل‌ها

- `send-test-superadmin.sh` : گرفتن توکن SuperAdmin (با استفاده از `scripts/verify-user/verify.sh`) و ارسال نوتیفیکیشن تستی.

## پیش‌نیازها

- `bash`, `curl`, `python3`
- دسترسی اجرای اسکریپت‌ها: `chmod +x scripts/push/send-test-superadmin.sh`
- برای گرفتن خودکار OTP: اسکریپت `scripts/verify-user/verify.sh` باید کار کند (این اسکریپت خودش از `scripts/otp-reader/read.sh` برای خواندن OTP از Redis استفاده می‌کند).

## اجرا

```bash
./scripts/push/send-test-superadmin.sh
```

## تنظیمات (Environment Variables)

- `PHONE` (پیش‌فرض: `09150501658`) شماره SuperAdmin
- `SERVER` (پیش‌فرض: `198.51.100.155`) آی‌پی سرور
- `IDENTITY_PORT` (پیش‌فرض: `5280`) پورت Identity (از طریق Gateway هم کار می‌کند)
- `GATEWAY_URL` (پیش‌فرض: `http://198.51.100.155:5280`)
- `NOTIFICATION_URL` (پیش‌فرض: `http://198.51.100.155:5260`)
- `ACCESS_TOKEN` اگر توکن آماده دارید، این مقدار را ست کنید تا اسکریپت مرحله گرفتن OTP/Verify را رد کند.

نمونه:

```bash
ACCESS_TOKEN="YourJwtTokenHere" ./scripts/push/send-test-superadmin.sh
```

## نکات مهم

1) اگر `Push/send` روی گیت‌وی `404` بدهد، اسکریپت خودکار می‌رود روی `NotificationService` مستقیم (`:5260`).

2) اگر `Push/send` روی `NotificationService` خطای `401` داد:
   - یعنی `NotificationService` توکن را قبول نکرده (معمولاً به خاطر mismatch بودن `JWT_SECRET` یا `Jwt:Issuer/Jwt:Audience`).
   - تنظیم درست باید با Identity/Gateway یکی باشد:
     - `Issuer = IdentityService`
     - `Audience = IdentityClients`
     - `JWT_SECRET` مشترک

3) حتماً قبل از ارسال، از سمت کلاینت subscription ساخته شده باشد (فعال‌سازی نوتیفیکیشن در سایت). فعلاً repositoryها `InMemory` هستند و با ریستارت سرویس پاک می‌شوند.
## Purpose
هدف این سند ارائه راهنمای دقیق، به‌روز و قابل اتکا برای این بخش است.

## Scope
این سند محدوده استفاده عملیاتی، نگهداری و مرزهای یکپارچه‌سازی را پوشش می‌دهد.

## Prerequisites
- پیش‌نیازهای اجرا نصب شده باشند.
- مقادیر محیطی لازم تنظیم شده باشند.
- دسترسی‌های موردنیاز فراهم باشد.

## Configuration
- مقادیر حساس اجرا باید در env اصلی/واقعی نگهداری شوند.
- نسخه پروژه و نسخه env اصلی باید همگام باشند.

## Run / Usage
- از دستورات و جریان‌های اجرایی همین سند استفاده کنید.
- در صورت وجود، اسکریپت‌های پروژه را مبنا قرار دهید.

## Validation / Verification
- رفتار را با تست‌ها/health-checkهای موجود بررسی کنید.
- کیفیت مستندات را با `scripts/docs/audit.sh` اعتبارسنجی کنید.

## Troubleshooting
- لاگ سرویس و تغییرات اخیر کانفیگ/نسخه را بررسی کنید.
- قبل از rollback، مقادیر env اصلی را دوباره اعتبارسنجی کنید.

## Change Log
- 2026-02-17: تکمیل ساختاری سکشن‌های استاندارد طبق حاکمیت مستندسازی.

## Ownership
- Owner: Platform Engineering
