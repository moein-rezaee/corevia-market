# Order Service (سرویس سفارش)

[English](./README.md) | [فارسی](./README.fa.md)

این سرویس مالک intent سفارش بازار است و Quotation سپیدار را از طریق SepidarGateway sync می‌کند. در حالت `SepidarRest`، checkout ابتدا یک سفارش محلی cache-backed می‌سازد و worker پس‌زمینه Quotation متناظر را در سپیدار sync می‌کند تا کندی پاسخ سپیدار مسیر checkout سبد را block نکند.

## پیکربندی

- تنظیمات غیرحساس:
  - `OrderService/OrderService.Api/appsettings.json`
    - `Jwt`: تنظیمات اعتبارسنجی توکن (Issuer/Audience)
    - `Swagger`: عنوان/توضیح/نسخه سواگر
    - `HttpClientRest`: تنظیمات client مشترک برای اتصال به SepidarGateway (`TimeoutSeconds`, `RetryCount`, `RetryBaseDelayMilliseconds`)
    - `Order:SepidarSync`: کنترل‌های sync غیرهمزمان Quotation (`Enabled`, `CacheTtlMinutes`, `MaxAttempts`, `RetryDelaySeconds`)
    - `Sepidar.Provider`: انتخاب پروایدر (`Rest` یا `DB`)
    - `SepidarDb`: تنظیمات اتصال دیتابیس (در صورت استفاده از پروایدر DB)
    - `ServiceProvider.DefaultProvider`: پروایدر فعال زیرساخت (`SepidarRest` یا `SepidarDB`)
  - تنظیمات واسط Woo برای مشتری از Consul و با `AddConfigLoaderExtension(...)` خوانده می‌شود: `QuotationCommissionBroker:Enabled`، `BrokerPartyCode` و `SalePortionPercent`. پیش‌فرض خاموش است؛ این مقادیر محرمانه نیستند و در Vault قرار نمی‌گیرند. تغییرات با restart سرویس اعمال می‌شوند.
- متغیرهای محیطی:
  - `OrderService/OrderService.Api/.env`
    - `ASPNETCORE_ENVIRONMENT`
    - `ASPNETCORE_URLS`
    - `SEPIDAR_BASE_URL` (مثال: `http://sepidar-gateway:5090`)
    - `SERVICE_PROVIDER`: override برای انتخاب پروایدر (`SepidarRest` یا `SepidarDB`)
    - `SEPIDAR_PROVIDER_NAME`: نام پروایدر برای تولید BusinessId (پیش‌فرض: `sepidar`)
    - `SQLSERVER_HOST`, `SQLSERVER_PORT`, `SQLSERVER_DB`, `SQLSERVER_USER`, `SQLSERVER_PASSWORD`: اتصال SQL Server (در صورت استفاده از پروایدر DB)
    - `JWT_SECRET` (باید با IdentityService یکسان باشد)
    - `ORDER_APP_VERSION`

## ایونت‌های یکپارچگی

OrderService ایونت‌های خود را از طریق EventBus با payloadهای JSON camelCase و کلیدهای `event.orderservice.<eventname>` منتشر می‌کند:

| Event                 | Routing Key                              | فیلدها                                                                                                   |
| --------------------- | ---------------------------------------- | -------------------------------------------------------------------------------------------------------- |
| `OrderCreated`        | `event.orderservice.ordercreated`        | `orderId, orderNumber, customerId, addressId, currencyId, saleTypeId, totalAmount, itemCount, orderDate` |
| `OrderClosed`         | `event.orderservice.orderclosed`         | `orderId, orderNumber, customerId, totalAmount`                                                          |
| `OrderDeleted`        | `event.orderservice.orderdeleted`        | `orderId, orderNumber, customerId, reason`                                                               |
| `OrderExpiring`       | `event.orderservice.orderexpiring`       | `orderId, orderNumber, customerId, expirationDate, daysUntilExpiration`                                  |
| `OrderUnclosed`       | `event.orderservice.orderunclosed`       | `orderId, orderNumber, reason`                                                                           |
| `OrderUpdated`        | `event.orderservice.orderupdated`        | `orderId, orderNumber, updatedFields`                                                                    |
| `OrdersClosedBatch`   | `event.orderservice.ordersclosedbatch`   | `orderIds, count`                                                                                        |
| `OrdersUnclosedBatch` | `event.orderservice.ordersunclosedbatch` | `orderIds, count, reason`                                                                                |

تمام پیام‌ها شامل متادیتای `IntegrationEvent` (مثل `eventId`, `occurredOn`, `sourceService`, `correlationId?`) هستند.

## یکپارچگی با سپیدار

این سرویس از دو پروایدر برای یکپارچگی با سپیدار پشتیبانی می‌کند:

### SepidarRest (پیش‌فرض)

- از `HttpClientRestExtension` مشترک استفاده می‌کند که به‌صورت `IHttpRestClient` inject می‌شود.
- `OrderService.Infrastructure.SepidarRest` مسیرهای `/v1/api/...` سپیدار را از طریق SepidarGateway صدا می‌زند.
- از عملیات CRUD کامل از طریق REST API پشتیبانی می‌کند.
- در حالت `SepidarRest`، persistence اختیاری مبتنی بر SQL نادیده گرفته می‌شود تا startup سرویس به SQL Server وابسته نباشد.
- فلوهای `Me/Orders` و ایجاد سفارش مبتنی بر شماره موبایل، مشتری جاری را از endpoint cache-backed مربوط به `CustomerService/ByPhone` resolve می‌کنند.
- اگر در ایجاد سفارش `CustomerId` ارسال نشود، سرویس بر اساس اطلاعات صورتحساب/مشتری، مشتری را از CustomerService resolve یا ایجاد می‌کند و سپس سفارش را ثبت می‌کند.

### SepidarDB

- دسترسی مستقیم SQL Server سپیدار برای خواندن و ثبت پیش‌فاکتور.
- `OrderService.Infrastructure.SepidarDB` پیش‌فاکتور و اقلام آن را ثبت می‌کند؛ برای سفارش Woo، در صورت فعال‌بودن `QuotationCommissionBroker` در کانفیگ مشتری، سهم تنظیم‌شده را نیز در همان تراکنش در `SLS.QuotationCommissionBroker` می‌نویسد.
- upstream می‌تواند `ProductCode` اختیاری را کنار `ItemId` بفرستد. در صورت ارسال، کد پیش از ایجاد مشتری یا ثبت Quotation از Catalog verify می‌شود؛ کد پیدا‌نشده/غیرفعال به `ItemRef` خام سپیدار عبور نمی‌کند. نبود فیلد رفتار legacy را حفظ می‌کند.
- واسط با کد حساب تفصیلی خوانده‌شده از Consul به یک `GNR.Party` فعال با `IsBroker=1` resolve می‌شود؛ نگاشت پیدا‌نشده یا مبهم کل تراکنش را fail می‌کند.
- شناسهٔ همه رکوردهای جدید سپیدار، از جمله ردیف واسط، از `FMK.spGetNextId` و از طریق `SepidarDbWriteCoordinator` دریافت می‌شود.

برای تغییر پروایدر، `SERVICE_PROVIDER=SepidarDB` را در `.env` یا `ServiceProvider:DefaultProvider` را در `appsettings.json` تنظیم کنید.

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

- 2026-10-02: ثبت واسط/درصد سهم قابل‌تنظیم برای پیش‌فاکتور Woo و دریافت شناسهٔ ردیف آن از stored procedure سپیدار مستند شد.

- 2026-05-29: ایجاد سفارش در نبود `CustomerId` ابتدا مشتری را با اطلاعات صورتحساب/مشتری در Sepidar resolve یا ایجاد می‌کند و سپس سفارش ثبت می‌شود.
- 2026-04-23: parse پاسخ `Customer/ByPhone` برای فلوهای self-service سفارش اصلاح شد تا payload canonical مستقیم باعث خالی‌شدن اشتباه نتایج نشود.
- 2026-04-23: روشن‌سازی شد که startup در `SepidarRest` وابستگی persistence اختیاری مبتنی بر SQL را نادیده می‌گیرد و bootstrap runtime همچنان از `AddConfigLoaderExtension(...)` عبور می‌کند.
- 2026-02-17: تکمیل ساختاری سکشن‌های استاندارد طبق حاکمیت مستندسازی.

## Ownership

- Owner: Platform Engineering
