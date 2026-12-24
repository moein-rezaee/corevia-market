[English](./overview.md) | [فارسی](./overview.fa.md)

# نمای کلی مهاجرت Runtime در OTPService

## Context
- سرویس: `OTPService`
- مالک مهاجرت: تیم OTPService با همکاری Platform Engineering
- shared extensionهای مرتبط:
	- `ConfigCenterExtension`
	- `SecretStoreExtension`
	- `ConfigLoaderExtension`
	- `Logging`
	- `ErrorHandling`
- محیط‌های runtime/deployment مرتبط:
	- استقرار production با Docker Compose (`OTPService/docker-compose.yml`)
	- جاب استقرار GitLab (`deploy:otp-service`)

## Current State
- فایل‌های runtime محلی:
	- `OTPService.Api/appsettings.json`: فقط مقادیر غیرحساس (`Cache`، `Otp`، `Swagger`)
	- فایل واقعی `OTPService.Api/.env`: کلیدهای bootstrap برای دسترسی providerها (`CONSUL_*`، `VAULT_*`، path/prefix)، نسخه سرویس، URL سرویس‌ها
	- `OTPService/docker-compose.yml`: mount کردن `.env` و `appsettings.json`
	- `OTPService.Api/Program.cs`: اجرای `AddConfigLoaderExtension(...)` قبل از bind شدن options
- وضعیت متمرکز فعلی:
	- Consul config: کلیدهای غیرحساس runtime زیر `nikplus/online-shop/prd/otp-service`
	- Vault secrets: کلیدهای حساس زیر `nikplus/online-shop/prd/otp-service`
	- Consul service discovery: باید registration سرویس `otp-service` با health مسیر `/health` موجود باشد
- ریسک‌های فعلی:
	- نبود token/prefix/path معتبر باعث شکست startup می‌شود
	- drift در registration discovery می‌تواند باعث روت شدن به instance ناسالم شود

## Runtime ارسال OTP
- درخواست معتبر، کد رمزنگاری‌شده را ذخیره و یک `OtpNotificationMessage` را در صف محدود داخل فرایند OTP می‌پذیرد.
- API بعد از پذیرفته‌شدن در صف پاسخ می‌دهد و منتظر پاسخ provider پیامک نمی‌ماند.
- چهار worker پس‌زمینه پیام‌ها را از طریق `NotificationService` تحویل می‌دهند و target مربوط به Push مکمل فعلی را نیز حفظ می‌کنند.
- خطاهای provider در لاگ OTPService قابل مشاهده می‌مانند، بدون اینکه شماره موبایل یا مقدار OTP در لاگ ثبت شود.

## Target State
- انتقال تنظیمات غیرحساس به Consul:
	- `Otp:*`، تنظیمات پیش‌فرض cache و مقادیر غیرحساس مشابه
- انتقال secrets به Vault:
	- `JWT_SECRET`، `CACHE_ENCRYPTION_KEY`، مقادیر حساس `REDIS_*`
- انتقال metadata مربوط به discovery/health به Consul:
	- registration سرویس `otp-service` + check مسیر `/health`
- فایل‌های محلی باقی‌مانده بعد از مهاجرت:
	- `appsettings.json` (فقط defaults غیرحساس)
	- `.env` (فقط bootstrap/provider connectivity و نسخه سرویس)
- کلیدهای حذف‌شده از فایل‌های محلی:
	- secrets هاردکدشده runtime در `.env`

## Scope
- در محدوده:
	- ترتیب bootstrap در startup و DI wiring برای ConfigLoader/ConfigCenter/SecretStore
	- کلیدهای bootstrap در env و تزریق آن‌ها در deploy
	- به‌روزرسانی specهای runtime migration (`overview`، `contracts`، `acceptance`، `changelog`)
- خارج از محدوده:
	- تغییر payload قراردادهای عمومی API
	- جایگزینی integration فعلی cache یا notification

## Key Classification Summary
- کلیدهای Consul برای create/update:
	- `otp/code-length`
	- `otp/expiry-minutes`
	- `otp/notification-template-key`
	- `cache/default-provider`
	- `swagger/enabled`
	- `swagger/documents/0/name`
	- `swagger/documents/0/title`
	- `swagger/documents/0/version`
	- `swagger/documents/0/description`
	- `swagger/security/enable-bearer`
	- `swagger/ui/enable`
	- `swagger/ui/route-prefix`
	- `swagger/ui/expose-in-production`
	- `swagger/ui/display-request-duration`
	- `swagger/ui/enable-filter`
	- `swagger/ui/default-models-expand-depth`
- کلیدهای Vault برای create/update:
	- `JWT_SECRET`
	- `CACHE_ENCRYPTION_KEY`
	- `REDIS_HOST`
	- `REDIS_PORT`
	- `REDIS_USERNAME`
	- `REDIS_PASSWORD`
- registration/checkهای discovery برای create/update:
	- نام سرویس: `otp-service`
	- health check: `/health`
	- پورت سرویس: `5254`
- کلیدهایی که از فایل محلی حذف می‌شوند:
	- `JWT_SECRET` هاردکدشده
	- `CACHE_ENCRYPTION_KEY` هاردکدشده
	- credentialهای هاردکدشده `REDIS_*`

## Risks
- عدم تطابق policy/provider access: token runtime نتواند مسیرهای Consul/Vault را بخواند
- خطای ترتیب bootstrap: اجرای دیرهنگام `AddConfigLoaderExtension(...)` باعث bind شدن با مقادیر stale می‌شود
- ریسک fallback ناخواسته: اگر deploy متغیرهای اجباری را enforce نکند، خطا دیر آشکار می‌شود
- ریسک سازگاری deployment/runtime: CI/CD باید متغیرهای OTP را به‌شکل service-specific تزریق کند

## Last Updated
- 2026-04-09

## Purpose

هدف اصلی و کاربرد این بخش یا ماژول.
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
