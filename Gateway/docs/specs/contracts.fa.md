# قراردادهای مهاجرت Runtime در Gateway

[English](./contracts.md) | [فارسی](./contracts.fa.md)

## قرارداد ممیزی محلی
- `appsettings.json` بازبینی شد: بله (`Jwt`، `Swagger` و `SwaggerEndPoints` غیرحساس)
- فایل واقعی `.env` بازبینی شد: بله (secret محلی hardcoded حذف شد)
- `docker-compose.yml` بازبینی شد: بله
- `Program.cs` بازبینی شد: بله (ترتیب bootstrap اصلاح شد)
- کلیدهای محلی تکراری/بدون‌استفاده حذف شدند: بله

## قرارداد دسته‌بندی
- کلیدهای کانفیگ در Consul:
	- `jwt/issuer`
	- `jwt/audience`
	- `swagger/enabled`
	- `swagger/documents/0/{name,title,version,description}`
	- `swagger/ui/{enable,route-prefix,expose-in-production,display-request-duration,enable-filter,default-models-expand-depth,show-extensions}`
	- `swagger-end-points/<index>/key`
	- `swagger-end-points/<index>/config/0/{name,version,url}`
- کلیدهای محرمانه در Vault:
	- `JWT_SECRET`
- آیتم‌های Service Discovery در Consul:
	- نام رجیستری سرویس: `gateway`
	- شناسه رجیستری سرویس: `nikplus-prd-online-shop-gateway-5280`
	- شناسه چک سرویس: `service:nikplus-prd-online-shop-gateway-5280`
	- مسیر Health: `/health`
	- پورت سرویس: `5280`
- کلیدهای Bootstrap محلی باقی‌مانده:
	- `ASPNETCORE_URLS`
	- `CONSUL_HTTP_ADDR`
	- `CONSUL_HTTP_TOKEN`
	- `CONFIG_CENTER_PREFIX`
	- `VAULT_ADDR`
	- `VAULT_TOKEN`
	- `SECRET_STORE_PATH`
	- `GATEWAY_APP_VERSION`

## قرارداد Fallback
- fallback غیرحساس در `appsettings.json` عمدا نگه داشته می‌شود تا startup گیت‌وی در اختلال موقت providerها پایدار بماند.
- در حالت سلامت providerها، مقادیر Consul اولویت دارند.
- اگر داده متمرکز `SwaggerEndPoints` ناسازگار/معیوب باشد، startup گیت‌وی نباید متوقف شود؛ UI تجمیعی Swagger می‌تواند با لاگ خطا غیرفعال شود.

## قرارداد نام‌گذاری
- Prefix در Consul:
	- `nikplus/online-shop/prd/gateway`
- قرارداد اسکیمای `SwaggerEndPoints` (الزامی):
	- `SwaggerEndPoints` باید به‌صورت آرایه bind شود، نه map/object.
	- نمونه فرمت معتبر:
		- `swagger-end-points/0/key=identity`
		- `swagger-end-points/0/config/0/url=http://identity-service:5270/swagger/v1/swagger.json`
	- نمونه فرمت نامعتبر (ممنوع):
		- `swagger-end-points/identity/config/0/url=...`
	- دلیل:
		- ساختار object نام‌دار می‌تواند در `SwaggerForOcelot` برخورد key در startup ایجاد کند و دسترس‌پذیری gateway را مختل کند.
- مسیر Secret در Vault:
	- `nikplus/online-shop/prd/gateway`

## قرارداد ترتیب Bootstrap
- `AddConfigLoaderExtension(...)` قبل از registrationهای JWT/Swagger/Ocelot اجرا می‌شود.

## قرارداد اعتبارسنجی
- خوانایی Provider با credential واقعی: بله
- تزریق در `IConfiguration`: بله
- رجیستری Discovery و سلامت `/health`: بله
- شناسه‌های عملیاتی `ServiceID/CheckID` در Consul اعتبارسنجی شد: بله
- داده معیوب `SwaggerEndPoints` در Consul باعث crash فرآیند گیت‌وی نمی‌شود: بله (تنزل graceful در Swagger UI)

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
