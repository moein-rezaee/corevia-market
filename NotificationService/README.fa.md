[English](./README.md) | [فارسی](./README.fa.md)

# سرویس اعلان (Notification Service)


سرویس اعلان مسئول ارسال پیامک از طریق پروایدرهای Kavenegar/Farapayamak با استفاده از `SmsExtension` مشترک است.

## پروژه‌ها

- `NotificationService.Api` – ASP.NET Core Web API
- `NotificationService.Application` – CQRS + MediatR + FluentValidation
- `NotificationService.Domain` – موجودیت‌ها و پورت‌ها
- `NotificationService.Infrastructure` – پیاده‌سازی پروایدرها

## پیکربندی

### تنظیمات Appsettings (`NotificationService.Api/appsettings.json`)

| بخش | کلیدها | هدف |
| --- | --- | --- |
| `Sms` | `DefaultProvider` | انتخاب پروایدر پیش‌فرض (`Kavenegar` یا `Farapayamak`) |
| `NotificationSms` | `Templates:Otp` | `bodyId` الگوی OTP (برای فراپیامک: `93848`) |
| `NotificationSms` | `Templates:PaymentWalletReceiptRegistered` | `bodyId` الگوی رسید شارژ کیف پول (`206405`) |
| `NotificationSms` | `Templates:PaymentInvoiceRegistered` | `bodyId` الگوی ثبت فاکتور خرید آنلاین (`180507`) |
| `PushNotification` | `DefaultProvider`، `DefaultIcon`، `DefaultBadge`، `DefaultTtl` | پیش‌فرض‌های اعلان پوش |
| `Jwt` | `Issuer`، `Audience` | متادیتای JWT (غیرحساس) |
| `Swagger` | `Title`، `Description`، `Version` | متادیتای Swagger |

`NotificationService.Api/appsettings.json` یک فایل bootstrap غیرحساس و اجباری است و در استقرارهای production باید همیشه JSON معتبر و غیرخالی بماند.

### متغیرهای محیطی (`NotificationService.Api/.env`)

| کلید | توضیح |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | محیط اجرا (`Production`، `Development` و ...) |
| `NOTIFICATION_APP_VERSION` | نسخه زمان اجرای سرویس برای نمایش در endpoint ریشه |
| `CONSUL_HTTP_ADDR` | آدرس پایه Consul برای خواندن کانفیگ متمرکز |
| `CONSUL_HTTP_TOKEN` | توکن ACL کنسل برای خواندن KV (در صورت فعال بودن ACL) |
| `CONFIG_CENTER_PREFIX` | پیشوند کلیدهای Consul برای بارگذاری تنظیمات NotificationService |
| `VAULT_ADDR` | آدرس پایه Vault برای دسترسی به provider سکرت |
| `VAULT_TOKEN` | توکن Vault برای خواندن سکرت در زمان اجرا |
| `SECRET_STORE_PATH` | مسیر Vault برای بارگذاری سکرت های زمان اجرای NotificationService |

سکرت‌هایی مثل `JWT_SECRET`، `VAPID_*` و credentialهای providerها از Vault و با `ConfigLoaderExtension` در `IConfiguration` بارگذاری می‌شوند.
bootstrap مربوط به web push به‌صورت fail-fast اجرا می‌شود؛ اگر `VAPID_SUBJECT`، `VAPID_PUBLIC_KEY` یا `VAPID_PRIVATE_KEY` بعد از merge کانفیگ‌ها وجود نداشته باشند، startup با exception شفاف متوقف می‌شود.

## اندپوینت‌ها

### ارسال پیامک

| متد | مسیر | توضیح | احراز هویت |
|-----|------|-------|------------|
| POST | `/v1/api/Notifications/Send` | ارسال پیامک | عمومی |

#### بدنه درخواست

```json
{
  "PhoneNumber": "09xxxxxxxxx",
  "TemplateKey": "Otp",
  "Parameters": ["12345"]
}
```

#### پاسخ موفق

```json
{
  "success": true,
  "provider": "Farapayamak"
}
```

## اجرای محلی

```bash
cd NotificationService/NotificationService.Api
dotnet restore
dotnet run
```

یا از ریشه‌ی سرویس:

```bash
cd NotificationService
dotnet run --project NotificationService.Api/NotificationService.Api.csproj
```

سرویس روی پورت تعریف‌شده در `.env` شروع می‌شود. Swagger UI در `http://localhost:5260/swagger/index.html` در دسترس است.

## Docker Compose

```bash
docker compose -f NotificationService/docker-compose.yml up --build
```

پیش از اجرای Compose مطمئن شوید شبکه‌ی `online-shop` ایجاد شده باشد (`docker network create online-shop`).

## نکات

- پروایدر پیش‌فرض از `Sms:DefaultProvider` در `appsettings.json` خوانده می‌شود.
- `builder.AddConfigLoaderExtension()` قبل از bind شدن optionها اجرا می‌شود و کانفیگ متمرکز را به `IConfiguration` تزریق می‌کند.
- `builder.Services.AddPushNotificationExtensionWithValidation(...)` وجود سکرت‌های ضروری `VAPID_*` را در startup بررسی می‌کند و failure را به زمان request موکول نمی‌کند.
- هر دو پروایدر می‌توانند هم‌زمان پیکربندی شوند و از طریق الگوی کارخانه در زمان اجرا انتخاب شوند.
- برای تست، می‌توانید پروایدر Fake را فعال کنید که پیامک را لاگ می‌کند بدون ارسال واقعی.
- شواهد migration زمان اجرا برای این سرویس در [docs/RUNTIME_MIGRATION_CHECKLIST.fa.md](./docs/RUNTIME_MIGRATION_CHECKLIST.fa.md) ثبت شده است.

## پورت پیش‌فرض

- **5260** (HTTP)

<!-- OPS_BASELINE_2026_02_17_FA -->
## خط‌مشی عملیاتی (2026-02-17)

- سیاست ری‌استارت Docker در فایل‌های compose سرویس‌ها یکپارچه و روی `restart: always` تنظیم شده است.
- محدودیت منابع سرویس‌ها از compose کنترل می‌شود (`deploy.resources.limits`) و باید با رفتار محیط واقعی هم‌راستا بماند.
- برای نگهداری و پاکسازی محیط واقعی، از اسکریپت `scripts/cleaner/remote-cleaner.sh` روی لوکال استفاده کنید تا دستورات روی سرور اجرا شوند.
- بررسی دوره‌ای پیشنهادی:
  - `./scripts/cleaner/remote-cleaner.sh status`
  - `./scripts/cleaner/remote-cleaner.sh once`

## هدف
این سند راهنمای عملیاتی و یکپارچه‌سازی سرویس اعلان را به صورت به‌روز و قابل اتکا ارائه می‌کند.

## محدوده
این سند محدوده رفتار سرویس، پیکربندی، اجرا، اعتبارسنجی و عیب‌یابی را پوشش می‌دهد.

## پیش‌نیازها
- پیش‌نیازهای اجرا نصب شده باشند.
- مقادیر محیطی لازم تنظیم شده باشند.
- دسترسی‌های موردنیاز فراهم باشد.

## پیکربندی
- مقادیر حساس اجرا باید در env اصلی/واقعی نگهداری شوند.
- نسخه پروژه و نسخه env اصلی باید همگام باشند.

## اجرا / استفاده
- از دستورات و جریان‌های اجرایی همین سند استفاده کنید.
- در صورت وجود، اسکریپت‌های پروژه را مبنا قرار دهید.

## اعتبارسنجی / بررسی
- رفتار را با تست‌ها/health-checkهای موجود بررسی کنید.
- کیفیت مستندات را با `scripts/docs/audit.sh` اعتبارسنجی کنید.

## عیب‌یابی
- لاگ سرویس و تغییرات اخیر کانفیگ/نسخه را بررسی کنید.
- قبل از rollback، مقادیر env اصلی را دوباره اعتبارسنجی کنید.

## تاریخچه تغییرات
- 2026-04-22: baseline معتبر و غیرخالی برای `appsettings.json` برگردانده شد تا startup سرویس در جریان ارسال OTP/اعلان به خاطر فایل خالی متوقف نشود و نسخه با `2.0.8` همگام شد.
- 2026-04-13: اعتبارسنجی fail-fast برای سکرت‌های ضروری `VAPID_*` در startup اضافه شد، چک‌لیست شواهد runtime migration سرویس ثبت شد، و نسخه با `2.0.7` همگام شد.
- 2026-04-08: اکستنشن bootstrap پیکربندی متمرکز اضافه شد تا مقادیر Consul و Vault قبل از bind شدن optionها وارد IConfiguration شوند و نسخه به `2.0.5` همگام شد.
- 2026-04-07: سیم‌کشی `ConfigCenterExtension` (Consul) و `SecretStoreExtension` (Vault) در startup انجام شد و نسخه با `2.0.4` همگام شد.
- 2026-02-17: تکمیل ساختاری سکشن‌های استاندارد طبق حاکمیت مستندسازی.

## مالکیت
- مالک: Platform Engineering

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
