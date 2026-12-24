[English](./contracts.md) | [فارسی](./contracts.fa.md)

# قراردادهای مهاجرت Runtime در SepidarGateway

## قرارداد ممیزی محلی
- `appsettings.json` بازبینی شد: بله (`Sepidar`، `Jwt`، `Swagger`، `Cache`، `HttpClientRest` غیرحساس)
- فایل واقعی `.env` بازبینی شد: بله (secretهای local hardcoded حذف شد)
- `docker-compose.yml` بازبینی شد: بله
- `Program.cs` بازبینی شد: بله (ترتیب bootstrap اصلاح شد)
- کلیدهای محلی تکراری/بدون‌استفاده حذف شدند: بله

## قرارداد دسته‌بندی
- کلیدهای کانفیگ در Consul:
	- `gateway/health/path`
	- `jwt/issuer`
	- `jwt/audience`
	- `sepidar/base-url`
	- `sepidar/generation-version`
	- `sepidar/register-device/endpoint`
	- `sepidar/register-device/integration-id-length`
	- `sepidar/users-login/endpoint`
	- `cache/default-provider`
	- `http-client-rest/default-provider`
	- `http-client-rest/timeout-seconds`
	- `http-client-rest/retry-count`
	- `http-client-rest/retry-base-delay-milliseconds`
	- `swagger/enabled`
	- `swagger/documents/0/{name,title,version,description}`
	- `swagger/security/{enable-bearer,description}`
	- `swagger/ui/{enable,route-prefix,expose-in-production,display-request-duration,enable-filter,default-models-expand-depth}`
- کلیدهای محرمانه در Vault:
	- `LOGIN_USERNAME`
	- `LOGIN_PASSWORD`
	- `JWT_SECRET`
	- `CACHE_ENCRYPTION_KEY`
- آیتم‌های Service Discovery در Consul:
	- نام رجیستری سرویس: `sepidar-gateway`
	- شناسه رجیستری سرویس: `nikplus-prd-online-shop-sepidar-gateway-5090`
	- شناسه چک سرویس: `service:nikplus-prd-online-shop-sepidar-gateway-5090`
	- مسیر Health: `/gateway/v1/api/Health`
	- پورت سرویس: `5090`
- کلیدهای Bootstrap محلی باقی‌مانده:
	- `ASPNETCORE_ENVIRONMENT`
	- `ASPNETCORE_URLS`
	- `CONSUL_HTTP_ADDR`
	- `CONSUL_HTTP_TOKEN`
	- `CONFIG_CENTER_PREFIX`
	- `VAULT_ADDR`
	- `VAULT_TOKEN`
	- `SECRET_STORE_PATH`
	- `SEPIDAR_GATEWAY_APP_VERSION`

## قرارداد Fallback
- fallback غیرحساس در `appsettings.json` عمدا نگه داشته می‌شود تا startup سرویس در اختلال موقت providerها پایدار بماند.
- در حالت سلامت providerها، مقادیر Consul اولویت دارند.

## قرارداد لاگ تشخیصی
- بازسازی curl downstream فقط وقتی سطح Debug فعال است انجام می‌شود.
- لاگ‌های Information در Production نباید curl بازسازی‌شده downstream را داشته باشند.
- مقدار Authorization قبل از format شدن curl در Debug باید mask شود.

## قرارداد نام‌گذاری
- Prefix در Consul:
	- `nikplus/online-shop/prd/sepidar-gateway`
- نمونه کلید نسبی Consul:
	- `sepidar/base-url`
	- `http-client-rest/timeout-seconds`
- مسیر Secret در Vault:
	- `nikplus/online-shop/prd/sepidar-gateway`
- نمونه کلید Secret در Vault:
	- `LOGIN_PASSWORD`
	- `JWT_SECRET`

## قرارداد ترتیب Bootstrap
- منابع پایه پیکربندی قبل از `AddConfigLoaderExtension(...)` اضافه می‌شوند: بله
- `AddConfigLoaderExtension(...)` قبل از registrationهای JWT/cache/http/sepidar/ocelot اجرا می‌شود: بله

## قرارداد اعتبارسنجی
- خوانایی Provider با credential واقعی: بله
- تزریق در `IConfiguration`: بله
- رجیستری Discovery در Consul: بله
- شناسه‌های عملیاتی `ServiceID/CheckID` در Consul اعتبارسنجی شد: بله
- مسیرهای smoke test:
	- `/gateway/v1/api/Health`
	- `/swagger`
	- `/`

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
