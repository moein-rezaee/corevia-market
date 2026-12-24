[English](./README.md) | [فارسی](./README.fa.md)

# سرویس OTP


سرویس OTP مسئول تولید، ذخیره‌سازی و اعتبارسنجی کدهای یک‌بار مصرف (OTP) است و ارسال آن‌ها را از طریق `NotificationService` انجام می‌دهد.

## پروژه‌ها

- `OTPService.Api` – ASP.NET Core Web API
- `OTPService.Application` – CQRS + MediatR + FluentValidation
- `OTPService.Domain` – موجودیت‌ها و پورت‌ها
- `OTPService.Infrastructure` – پیاده‌سازی کش و HTTP Client

## پیکربندی

### تنظیمات Appsettings (`OTPService.Api/appsettings.json`)

| بخش | کلیدها | هدف |
| --- | --- | --- |
| `Cache` | `DefaultProvider` | انتخاب پروایدر کش (`Redis` یا `Memory`، پیش‌فرض: Redis) |
| `Otp` | `CodeLength`، `ExpiryMinutes`، `NotificationTemplateKey` | طول کد OTP (پیش‌فرض: ۵)، زمان انقضا (پیش‌فرض: ۲ دقیقه) و کلید قالب نوتیفیکیشن (پیش‌فرض: `Otp`) |
| `Swagger` | `Title`، `Description`، `Version` | متادیتای Swagger |

### متغیرهای محیطی (`OTPService.Api/.env`)

| کلید | توضیح |
| --- | --- |
| `CONSUL_HTTP_ADDR` | آدرس Consul برای `ConfigCenterExtension` |
| `CONSUL_HTTP_TOKEN` | توکن runtime برای خواندن از Consul |
| `CONFIG_CENTER_PREFIX` | پیشوند اختصاصی سرویس در Consul (پیش‌فرض: `nikplus/online-shop/prd/otp-service`) |
| `VAULT_ADDR` | آدرس Vault برای `SecretStoreExtension` |
| `VAULT_TOKEN` | توکن runtime برای خواندن از Vault |
| `SECRET_STORE_PATH` | مسیر secret اختصاصی سرویس در Vault (پیش‌فرض: `nikplus/online-shop/prd/otp-service`) |
| `ASPNETCORE_URLS` | بایند هاست/پورت برای API (پیش‌فرض `http://+:5254`) |
| `NOTIFICATION_BASE_URL` | آدرس NotificationService |
| `OTP_APP_VERSION` | کلید نسخه runtime سرویس |

قرارداد resolve وابستگی Notification:
- منبع اصلی: `ServiceDiscovery:Services:Notification` (کلیدهای `ServiceName`/`ServiceNames`/`Scheme`)
- fallback سازگار: `NOTIFICATION_BASE_URL` از `IConfiguration` (env لودشده) وقتی discovery در دسترس نیست یا endpoint سالم برنمی‌گرداند

### نکات مهاجرت Runtime

- در `Program.cs`، `AddConfigLoaderExtension(...)` قبل از bind شدن optionها و registrationهای وابسته اجرا می‌شود.
- `ConfigCenterExtension` برای مقادیر غیرحساس runtime و `SecretStoreExtension` برای secretها register شده‌اند.
- کلیدهای runtime مربوط به `Swagger:*` در Consul متمرکز شده‌اند و `appsettings.json` فقط fallback default را نگه می‌دارد.
- secretهای هاردکدشده runtime از `.env` حذف شده‌اند و باید در Vault تامین شوند.
- registration سرویس `otp-service` در Consul باید با health مسیر `/health` و `Service.ID = nikplus-prd-online-shop-otp-service-5254` سالم نگه داشته شود.

## اندپوینت‌ها

### ارسال OTP

| متد | مسیر | توضیح | احراز هویت |
|-----|------|-------|------------|
| POST | `/v1/api/Otp/Send` | تولید و قرار دادن اعلان OTP در صف ارسال | عمومی |

#### بدنه درخواست

```json
{
  "PhoneNumber": "09xxxxxxxxx"
}
```

#### پاسخ موفق

`200 OK` با بدنه خالی. این پاسخ یعنی OTP ذخیره و برای ارسال پس‌زمینه پذیرفته شده است و منتظر رسیدن پیامک به گوشی نمی‌ماند.

### اعتبارسنجی OTP

| متد | مسیر | توضیح | احراز هویت |
|-----|------|-------|------------|
| POST | `/v1/api/Otp/Verify` | اعتبارسنجی کد OTP | عمومی |

#### بدنه درخواست

```json
{
  "PhoneNumber": "09xxxxxxxxx",
  "Code": "12345"
}
```

#### پاسخ موفق

```json
{
  "valid": true
}
```

## اجرای محلی

```bash
cd OTPService/OTPService.Api
dotnet restore
dotnet run
```

یا از ریشه‌ی سرویس:

```bash
cd OTPService
dotnet run --project OTPService.Api/OTPService.Api.csproj
```

سرویس روی پورت تعریف‌شده در `.env` شروع می‌شود. Swagger UI در `http://localhost:5254/swagger/index.html` در دسترس است.

## Docker Compose

```bash
docker compose -f ../corevia-legacy/prod/redis/docker-compose.yml -f OTPService/docker-compose.yml up --build
```

پیش از اجرای Compose مطمئن شوید شبکه‌ی `online-shop` ایجاد شده باشد (`docker network create online-shop`).

## نکات

- OTPService از `ICacheService.SetEncryptedAsync` برای ذخیره کد و `GetDecryptedAsync` برای بازیابی استفاده می‌کند.
- HTTPS فقط در صورت وجود `https` در `ASPNETCORE_URLS` فعال می‌شود تا Swagger در Docker (HTTP) کار کند.
- برای ارسال SMS نیاز به اجرای NotificationService دارید یا باید `NOTIFICATION_BASE_URL` به نمونه‌ای معتبر اشاره کند.
- کد OTP به‌صورت رمزنگاری‌شده در Redis ذخیره می‌شود و پس از اعتبارسنجی موفق حذف می‌شود.
- جاب deploy در CI قبل از `docker compose up` وجود متغیرهای OTP مربوط به Consul/Vault را enforce می‌کند.
- متغیرهای `OTP_DISCOVERY_*` از env محلی حذف شدند چون metadata مربوط به discovery جزو state عملیاتی Consul است، نه app config سرویس.

## پورت پیش‌فرض

- **5254** (HTTP)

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
- 2026-04-13: کلیدهای مرده discovery از env محلی حذف شد، reference صریح `ServiceDiscoveryExtension` اضافه شد، نسخه محلی بعدی با `2.0.5` همگام شد، و وضعیت واقعی Consul/Vault/discovery برای runtime مستقر `2.0.4` verify شد.
- 2026-04-09: مستند runtime با قرارداد Consul/Vault/ConfigLoader و discovery به‌روزرسانی شد.
- 2026-02-17: تکمیل ساختاری سکشن‌های استاندارد طبق حاکمیت مستندسازی.

## Ownership
- Owner: Platform Engineering
