[English](./acceptance.md) | [فارسی](./acceptance.fa.md)

# پذیرش مهاجرت Runtime در SepidarGateway

## سناریو ۱: ممیزی محلی و پاکسازی
- Given:
	- `SepidarGateway.Api/appsettings.json`، فایل واقعی `.env`، `docker-compose.yml` و `Program.cs` ممیزی شده‌اند
- When:
	- secretهای hardcoded محلی حذف می‌شوند
- Then:
	- fallbackهای غیرحساس در `appsettings.json` باقی می‌مانند
	- کلیدهای bootstrap در `.env` باقی می‌مانند

## سناریو ۲: کانفیگ و سکرت متمرکز
- Given:
	- Prefix در Consul و Path در Vault برای `sepidar-gateway` تنظیم شده است
- When:
	- سرویس با `CONSUL_*`، `VAULT_*`، `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH` معتبر بالا می‌آید
- Then:
	- تنظیمات Sepidar/Cache/HttpClientRest/Jwt/Swagger از Consul resolve می‌شوند
	- `LOGIN_USERNAME`، `LOGIN_PASSWORD`، `JWT_SECRET` و `CACHE_ENCRYPTION_KEY` از Vault resolve می‌شوند

## سناریو ۳: Discovery و Bootstrap
- Given:
	- Service discovery برای `sepidar-gateway` در Consul ثبت است و شناسه‌های عملیاتی canonical است:
	- `ServiceID=nikplus-prd-online-shop-sepidar-gateway-5090`
	- `CheckID=service:nikplus-prd-online-shop-sepidar-gateway-5090`
- When:
	- سرویس اجرا شده و `/gateway/v1/api/Health` سالم می‌ماند
- Then:
	- ورودی discovery سالم و قابل route است
	- ترتیب bootstrap به‌صورت `base sources -> AddConfigLoaderExtension(...) -> jwt/cache/http/sepidar registrations` حفظ می‌شود

## سناریو ۴: قابلیت اجرا در Fallback
- Given:
	- اتصال موقت به providerهای Consul/Vault قطع است
- When:
	- سرویس با fallback محلی appsettings بالا می‌آید
- Then:
	- startup پایه SepidarGateway موفق می‌ماند
	- warning logها حالت fallback را بدون افشای secret نشان می‌دهند

## سناریو ۵: diagnostics محدود Production
- Given سپیدارگیت‌وی با تنظیمات پیش‌فرض لاگ Production اجرا می‌شود
- When یک درخواست downstream ارسال می‌شود
- Then curl بازسازی‌شده در سطح Information ثبت نمی‌شود
- And فعال‌کردن Debug فقط representation دارای Authorization mask‌شده را ثبت می‌کند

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
