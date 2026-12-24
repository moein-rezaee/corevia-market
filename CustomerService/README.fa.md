[English](./README.md) | [فارسی](./README.fa.md)

> تریگر پایپلاین: به‌روزرسانی صرفاً مستنداتی برای اجرای مجدد استقرار (2026-03-13).

````markdown
# سرویس مشتری (Customer Service)

[English](./README.md)

سرویس مشتری اندپوینت‌های مشتری، دسته‌بندی، تلفن، آدرس و تقسیمات جغرافیایی را expose می‌کند و با سپیدار به‌عنوان منبع upstream یکپارچه شده است. داده‌ها در کش گرم نگه داشته می‌شوند تا اندپوینت‌های خواندنی حتی در صورت کندی یا عدم دسترسی سپیدار پاسخگو بمانند.

## پروژه‌ها

- `CustomerService.Api` – ASP.NET Core Web API
- `CustomerService.Application` – CQRS + MediatR + FluentValidation
- `CustomerService.Domain` – موجودیت‌ها و پورت‌ها
- `CustomerService.Infrastructure` – آداپتور سپیدار، کش، همگام‌سازی

## پیکربندی

پیکربندی بین `appsettings.json` (تمام مقادیر غیرحساس) و `.env` (اسرار و مقداردهی حساس) تقسیم شده است.

### انتخاب پروایدر سپیدار

سرویس از دو پروایدر برای دسترسی به داده‌ها پشتیبانی می‌کند:

- **پروایدر REST** (پیش‌فرض): از طریق `SepidarGateway` و HTTP API با سپیدار ارتباط برقرار می‌کند
- **پروایدر دیتابیس**: اتصال مستقیم SQL Server به دیتابیس سپیدار (سریع‌تر، بدون overhead HTTP)

پروایدر را از طریق متغیر محیطی `SEPIDAR_PROVIDER` انتخاب کنید:

```bash
# REST API (پیش‌فرض)
SEPIDAR_PROVIDER=Rest

# اتصال مستقیم دیتابیس
SEPIDAR_PROVIDER=Database
```

یا `Sepidar:Provider` را در `appsettings.json` تنظیم کنید:

```json
"Sepidar": {
  "Provider": "Rest"
}
```

### متغیرهای محیطی (`CustomerService.Api/.env`)

| کلید                                                            | توضیح                                                                              |
| --------------------------------------------------------------- | ---------------------------------------------------------------------------------- |
| `ASPNETCORE_ENVIRONMENT`, `ASPNETCORE_URLS`                     | محیط اجرا و بایند API                                                              |
| `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX` | bootstrap اتصال Consul و prefix کانفیگ سرویس (باید به `.../customer-service` برسد) |
| `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`                | bootstrap اتصال Vault و مسیر سکرت سرویس (باید به `.../customer-service` برسد)      |
| `CUSTOMER_APP_VERSION`                                          | نسخه runtime سرویس برای endpoint ریشه و image tag                                  |

مقادیر حساس runtime (credentialهای دیتابیس/کش، سکرت JWT و سکرت ServiceAuth) به‌صورت متمرکز در Consul/Vault نگه‌داری شده و از طریق `AddConfigLoaderExtension(...)` بارگذاری می‌شوند.
مصرف‌کننده‌های service discovery زیر `ServiceDiscovery:Services` پیکربندی می‌شوند. CustomerService endpointهای Sepidar و Identity را از همین subtree با فرمت استاندارد `nikplus-prd-online-shop-node-port` resolve می‌کند و لیست fallback را از `ServiceNames` می‌خواند.
Service discovery به‌صورت عملیاتی در Consul agent/catalog ثبت می‌شود و جزو کلیدهای app-config سرویس نیست.

### تنظیمات پیش‌فرض Appsettings (`CustomerService.Api/appsettings*.json`)

| بخش                         | کلیدها                                                                                                                                                                                                                                      | هدف                                                                                 |
| --------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------- |
| `ServiceDiscovery:Services` | `Sepidar{ServiceName,ServiceNames,Scheme}`، `Identity{ServiceName,ServiceNames,Scheme}`                                                                                                                                                     | اهداف discovery برای dependencyهای upstream که CustomerService با آن‌ها ارتباط دارد |
| `Sepidar`                   | `Provider` (پیش‌فرض: `"Rest"`), `TimeoutSeconds`, `CacheTtl` (`CustomersMinutes`, `CustomersSnapshotMinutes`, `CategoriesMinutes`, `CategoriesSnapshotMinutes`, `AdministrativeDivisionsMinutes`, `AdministrativeDivisionsSnapshotMinutes`) | نوع پروایدر و تنظیمات Timeout/TTL (دقیقه) برای کش اصلی و اسنپ‌شات موجودیت‌ها        |
| `SepidarDb`                 | `ProviderName`, `CommandTimeoutSeconds`, `DivisionTypes` (Country, Province, City)                                                                                                                                                          | تنظیمات اتصال مستقیم دیتابیس (فقط زمانی که `Provider=Database`)                     |
| `HttpClientRest`            | `DefaultProvider`, `TimeoutSeconds`, `RetryCount`, `RetryBaseDelayMilliseconds`                                                                                                                                                             | کانفیگ resiliency برای فراخوانی‌های سپیدار (timeout و retry)                        |
| `DataSync:Jobs`             | `CustomerCacheWarmup`, `AdministrativeDivisionsWarmup`                                                                                                                                                                                      | بازه اجرای جاب‌های همگام‌سازی کش                                                    |
| سایر                        | `Swagger`                                                                                                                                                                                                                                   | متادیتای Swagger                                                                    |

### کش

این سرویس از کتابخانه مشترک `CacheExtension` استفاده می‌کند. پروایدر پیش‌فرض از طریق `Cache:DefaultProvider` در `appsettings.json` انتخاب می‌شود. TTL پیش‌فرض هر موجودیت زیر `Sepidar:CacheTtl` تعریف شده است:

- `Cache:DefaultProvider`: `"Redis"` یا `"Memory"` (پیش‌فرض).
- `Sepidar:CacheTtl.CustomersMinutes` / `.CategoriesMinutes`: پیش‌فرض ۱ دقیقه و Snapshot متناظر (`CustomersSnapshotMinutes`، `CategoriesSnapshotMinutes`) به‌صورت پیش‌فرض ۶۰ دقیقه است تا fallback داشته باشیم.
- `Sepidar:CacheTtl.AdministrativeDivisionsMinutes`: پیش‌فرض ۱۲ ساعت (۷۲۰ دقیقه) و Snapshot آن (`AdministrativeDivisionsSnapshotMinutes`) به‌طور پیش‌فرض ۱۴۴۰ دقیقه نگهداری می‌شود.
- تمام این موجودیت‌ها از `ICacheSnapshotService` استفاده می‌کنند تا اگر سپیدار 5xx یا timeout داد، آخرین داده معتبر بلافاصله برگردانده شود.
- وقتی Redis انتخاب شود، از طریق متغیرهای محیطی پیکربندی کنید: `REDIS_HOST`، `REDIS_PORT`، و اختیاری `REDIS_USERNAME`، `REDIS_PASSWORD`. کلید `CACHE_ENCRYPTION_KEY` اختیاری رمزنگاری at-rest را فعال می‌کند.
- اگر Redis پیکربندی نشده یا انتخاب نشده باشد، پروایدر in-memory به‌صورت خودکار استفاده می‌شود.

### تقسیمات جغرافیایی

سپیدار ممکن است تقسیمات جغرافیایی را به‌صورت آرایه flat با discriminator `Type` یا به‌صورت آرایه‌های جداگانه `Countries/Provinces/Cities` برگرداند. سرویس هر دو را پشتیبانی می‌کند و می‌توانید کدهای نوع upstream را از طریق `Sepidar:DivisionTypes` در `appsettings.json` پیکربندی کنید:

```json
"Sepidar": {
  "DivisionTypes": { "Country": 1, "Province": 2, "City": 3 }
}
```

اگر گیت‌وی شما از کدهای دیگری استفاده می‌کند، آن‌ها را اینجا بدون نیاز به deploy مجدد تنظیم کنید.

## اجرای محلی

```bash
cd CustomerService/CustomerService.Api
dotnet restore
dotnet run
```

یا از ریشه‌ی سرویس:

```bash
cd CustomerService
dotnet run --project CustomerService.Api/CustomerService.Api.csproj
```

API روی پورت تعریف‌شده در `.env` شروع می‌شود. Swagger UI در `http://localhost:<port>/swagger/index.html` در دسترس است.

## Docker Compose

```bash
docker compose -f ../corevia-legacy/prod/redis/docker-compose.yml -f CustomerService/docker-compose.yml up --build
```

پوشه‌ی `CustomerService/data` برای نگه‌داری داده‌های پایدار inside کانتینر در نظر گرفته شده و به مسیر `/app/data` بایند می‌شود. پیش از اجرای Compose مطمئن شوید شبکه‌ی `online-shop` ایجاد شده باشد (`docker network create online-shop`).

## همگام‌سازی پس‌زمینه

دو جاب پس‌زمینه داده‌های سپیدار را گرم نگه می‌دارند:

- `CustomerCacheWarmup` (پیش‌فرض هر ۶۰ ثانیه) مشتری‌ها و دسته‌بندی‌ها را تازه می‌کند.
- `AdministrativeDivisionsWarmup` (پیش‌فرض هر ۱۲ ساعت) کشورها، استان‌ها و شهرها را تازه می‌کند.

فعال/غیرفعال‌سازی یا تنظیم بازه‌ها از طریق بخش `DataSync:Jobs` در `appsettings.json` (یا نسخه‌های محیطی مثل `appsettings.Production.json`).

## اندپوینت‌های اصلی

### محدودیت صفحه‌بندی

تمام اندپوینت‌های صفحه‌بندی‌شده مقدار `pageSize` را فقط بین ۱ تا ۱۰۰ می‌پذیرند؛ اگر مقدار بزرگ‌تر/کوچک‌تر ارسال شود، سرویس با خطای 422 و کد `InvalidPageSize` آن را رد می‌کند.

### مشتری (فقط کوئری)

- `GET /v1/api/Customer/Paged?pageNumber=&pageSize=` – لیست صفحه‌بندی‌شده از همه انواع
- `GET /v1/api/Customer/{id}` – دریافت با شناسه بیزنسی
- `GET /v1/api/Customer/ByPhone/{phone}` – پیدا کردن با شماره تلفن. مسیر پیش‌فرض (`fresh=false`) برای checkout مبتنی بر cache است و hydrate کامل از SepidarGateway انجام نمی‌دهد؛ callerهایی که تازگی upstream لازم دارند می‌توانند `fresh=true` بفرستند.

### مشتری حقیقی (RealCustomer)

- `POST /v1/api/RealCustomer` – ایجاد مشتری حقیقی (برمی‌گرداند `{ id }`)؛ نیازمند SuperAdmin یا توکن سرویس با scope `customer.write`
- `PUT /v1/api/RealCustomer/{id}` – ویرایش متادیتای مشتری حقیقی (204 No Content)
- `DELETE /v1/api/RealCustomer/{id}` – پروکسی حذف (سپیدار در حال حاضر حذف را رد می‌کند)
- `GET /v1/api/RealCustomer/Paged?pageNumber=&pageSize=` – لیست صفحه‌بندی‌شده مشتریان حقیقی
- `GET /v1/api/RealCustomer/{id}` – دریافت یک مشتری حقیقی

### مشتری حقوقی (LegalCustomer)

- `POST /v1/api/LegalCustomer` – ایجاد مشتری حقوقی (برمی‌گرداند `{ id }`)
- `PUT /v1/api/LegalCustomer/{id}` – ویرایش متادیتای مشتری حقوقی (204 No Content)
- `DELETE /v1/api/LegalCustomer/{id}` – پروکسی حذف (سپیدار در حال حاضر حذف را رد می‌کند)
- `GET /v1/api/LegalCustomer/Paged?pageNumber=&pageSize=` – لیست صفحه‌بندی‌شده مشتریان حقوقی
- `GET /v1/api/LegalCustomer/{id}` – دریافت یک مشتری حقوقی

کنترلرهای اضافی برای دسته‌بندی‌ها (`/v1/api/CustomerCategory`)، تلفن‌ها (`/v1/api/Phone`)، آدرس‌ها (`/v1/api/Address`)، شهرها (`/v1/api/City`)، استان‌ها (`/v1/api/Province`) و کشورها (`/v1/api/Country`) وجود دارد. برای عملیات نوشتن دسته‌بندی، رفتار به پروایدر بستگی دارد: در حالت `Database` عملیات create/update/delete فعال است و در حالت `Rest` خطای `BadRequest` مرتبط با عدم پشتیبانی پروایدر برگردانده می‌شود.

### استان

- `GET /v1/api/Province` – لیست کش‌شده استان‌ها (برای کلاینت‌های قدیمی)
- `GET /v1/api/Province/Paged?pageNumber=&pageSize=` – استان‌های صفحه‌بندی‌شده
- `GET /v1/api/Province/{id}` – استان با GUID
- `GET /v1/api/Province/ByCountry/{countryId}` – استان‌های یک کشور خاص

## نکات قرارداد

- موجودیت مشتری دیگر فیلد `Description` ریشه ندارد. توضیحات روی موجودیت‌های وابسته (مثل `Address.Description`، `Phone.Description`) در دسترس هستند.
- عملیات نوشتن بر اساس نوع مشتری جدا شده: از `/v1/api/RealCustomer` برای افراد حقیقی و `/v1/api/LegalCustomer` برای مشتریان حقوقی استفاده کنید.
- اندپوینت‌های صفحه‌بندی فیلترهای اختیاری برای تلفن، کد، کد ملی، کد اقتصادی، نام، نام خانوادگی، نام شرکت و عنوان را می‌پذیرند.
- تمام اندپوینت‌ها فقط `Id` را به‌صورت GUID expose می‌کنند. این `Id` همان BusinessId نگاشت‌شده (GUID دترمینستیک) است و شناسه‌های عددی upstream هرگز در قراردادها نمایش داده نمی‌شوند.

## پورت پیش‌فرض

- **5265** (HTTP)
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

- 2026-05-29: ایجاد مشتری حقیقی برای توکن‌های سرویس با scope `customer.write` در `POST /v1/api/RealCustomer` مجاز شد تا جریان‌های ثبت سفارش پشتیبانی شود.
- 2026-02-17: تکمیل ساختاری سکشن‌های استاندارد طبق حاکمیت مستندسازی.

## Ownership

- Owner: Platform Engineering
