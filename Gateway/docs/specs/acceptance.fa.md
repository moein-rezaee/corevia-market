# پذیرش مهاجرت Runtime در Gateway

[English](./acceptance.md) | [فارسی](./acceptance.fa.md)

## سناریو 1: ممیزی و پاکسازی محلی
- Given:
	- `Gateway.Api/appsettings.json`، `.env` واقعی، `docker-compose.yml` و `Program.cs` بازبینی شده‌اند
- When:
	- secretهای hardcoded محلی حذف می‌شوند
- Then:
	- fallback غیرحساس در `appsettings.json` باقی می‌ماند
	- کلیدهای bootstrap-only در `.env` باقی می‌ماند

## سناریو 2: کانفیگ و Secret متمرکز
- Given:
	- Prefix در Consul و مسیر Secret در Vault برای `gateway` تنظیم شده است
- When:
	- سرویس با `CONSUL_*`، `VAULT_*`، `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH` معتبر اجرا می‌شود
- Then:
	- تنظیمات JWT/Swagger/SwaggerEndPoints از Consul تامین می‌شود
	- `JWT_SECRET` از Vault تامین می‌شود

## سناریو 3: Discovery و Bootstrap
- Given:
	- رجیستری `gateway` در Consul وجود دارد و شناسه‌های عملیاتی canonical است:
	- `ServiceID=nikplus-prd-online-shop-gateway-5280`
	- `CheckID=service:nikplus-prd-online-shop-gateway-5280`
- When:
	- سرویس بالا می‌آید و `/health` پایدار می‌ماند
- Then:
	- discovery سالم و قابل مسیردهی است
	- ترتیب bootstrap برابر است با `base sources -> AddConfigLoaderExtension(...) -> ocelot/swagger/jwt registrations`

## سناریو 4: قابلیت اجرا در حالت Fallback
- Given:
	- دسترسی به Providerهای Consul/Vault موقتا قطع است
- When:
	- سرویس با fallback محلی appsettings اجرا می‌شود
- Then:
	- startup پایه gateway موفق باقی می‌ماند
	- لاگ هشدار فعال شدن fallback بدون افشای secret ثبت می‌شود

## آخرین به‌روزرسانی
- 2026-04-14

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
