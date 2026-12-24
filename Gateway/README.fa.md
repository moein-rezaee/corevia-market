[English](./README.md) | [فارسی](./README.fa.md)

# گیت‌وی (Gateway)


گیت‌وی API برای اکوسیستم OnlineShop که با Ocelot راه‌اندازی شده است. تمام ترافیک عمومی از طریق گیت‌وی در `http://localhost:5280` می‌گذرد و به سرویس‌های داخلی در شبکه مشترک `online-shop` هدایت می‌شود.

## نحوه کار

- فایل‌های route هر سرویس در کنار آن سرویس قرار دارند:
  - `IdentityService/ocelot.identity.json`
  - `OTPService/ocelot.otp.json`
  - `NotificationService/ocelot.notification.json`
  - `CustomerService/ocelot.customer.json`
  - `CatalogService/ocelot.catalog.json`
  - `BasketService/ocelot.basket.json`
  - `OrderService/ocelot.order.json`
  - `InvoiceService/ocelot.invoice.json`
  - `PaymentService/ocelot.payment.json`
- گیت‌وی این فایل‌ها را در زمان startup ادغام می‌کند و Ocelot را با پیکربندی ترکیبی اجرا می‌کند.
- مسیرهای upstream الگوی `/v1/api/<Controller>/...` را حفظ می‌کنند.

## Swagger Aggregation

گیت‌وی از `MMLib.SwaggerForOcelot` برای تجمیع Swagger همه سرویس‌ها استفاده می‌کند:

- `SwaggerEndPoints` در `Gateway.Api/appsettings.json` تمام URLهای Swagger سرویس‌ها را تعریف می‌کند.
- `SwaggerKey` در هر فایل `ocelot.*.json` باید با `Key` متناظر در `SwaggerEndPoints` گیت‌وی مطابقت داشته باشد (همه lowercase: identity, otp, customer و ...).
- SepidarGateway داخلی است و از Swagger گیت‌وی حذف شده است.
- فایل‌های Ocelot در ریشه هر سرویس قرار دارند و از طریق volume در docker-compose به کانتینر گیت‌وی mount می‌شوند.

## پیکربندی

### تنظیمات Appsettings (`Gateway.Api/appsettings.json`)

| بخش | کلیدها | هدف |
| --- | --- | --- |
| `Swagger` | `Title`، `Description`، `Version` و تنظیمات UI | متادیتای Swagger |
| `SwaggerEndPoints` | آرایه‌ای از سرویس‌ها | تعریف URLهای Swagger هر سرویس |
| `Jwt` | `Issuer`، `Audience` | تنظیمات اعتبارسنجی توکن |

این بخش‌ها به‌عنوان fallback غیرحساس نگه داشته می‌شوند و در runtime مقادیر Consul می‌تواند آن‌ها را override کند.

### متغیرهای محیطی (`Gateway.Api/.env`)

| کلید | توضیح |
| --- | --- |
| `ASPNETCORE_URLS` | بایند هاست/پورت برای API (پیش‌فرض `http://+:5280`) |
| `CONSUL_HTTP_ADDR` | آدرس Consul برای کانفیگ متمرکز |
| `CONSUL_HTTP_TOKEN` | توکن ACL مربوط به Consul |
| `CONFIG_CENTER_PREFIX` | پیشوند کلیدهای Consul برای سرویس |
| `VAULT_ADDR` | آدرس Vault |
| `VAULT_TOKEN` | توکن Vault |
| `SECRET_STORE_PATH` | مسیر Secret در Vault برای سرویس |
| `GATEWAY_APP_VERSION` | نسخه سرویس |

`JWT_SECRET` از Vault تامین می‌شود و نباید در `.env` محلی hardcode شود.

## اجرا

### Docker Compose

گیت‌وی در `docker-compose.yml` ریشه از طریق `include` گنجانده شده است:

```bash
docker compose up --build
```

پس از اجرا، مرور کنید:
- وضعیت گیت‌وی: `http://localhost:5280/`
- Swagger گیت‌وی: `http://localhost:5280/swagger`

### اجرای محلی

```bash
cd Gateway/Gateway.Api
dotnet run
```

## سرویس‌های متصل

| سرویس | پورت | SwaggerKey |
|-------|------|------------|
| Identity | 5270 | identity |
| OTP | 5254 | otp |
| Notification | 5260 | notification |
| Customer | 5265 | customer |
| Catalog | 5267 | catalog |
| Basket | 5269 | basket |
| Order | 5271 | order |
| Invoice | 5272 | invoice |
| Payment | 5273 | payment |

## پورت پیش‌فرض

- **5280** (HTTP)

````

<!-- OPS_BASELINE_2026_02_17_FA -->
## خط‌مشی عملیاتی (2026-02-17)

- سیاست ری‌استارت Docker در فایل‌های compose سرویس‌ها یکپارچه و روی `restart: always` تنظیم شده است.
- محدودیت منابع سرویس‌ها از compose کنترل می‌شود (`deploy.resources.limits`) و باید با رفتار محیط واقعی هم‌راستا بماند.
- برای نگهداری و پاکسازی محیط واقعی، از اسکریپت `scripts/cleaner/remote-cleaner.sh` روی لوکال استفاده کنید تا دستورات روی سرور اجرا شوند.
- بررسی دوره‌ای پیشنهادی:
  - `./scripts/cleaner/remote-cleaner.sh status`
  - `./scripts/cleaner/remote-cleaner.sh once`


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
