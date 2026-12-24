[English](./README.md) | [فارسی](./README.fa.md)

# سرویس کاتالوگ

سرویس کاتالوگ APIهای خواندنی مربوط به کالا، آیتم، قیمت، واحد، نوع فروش، ارز و انبار را با داده‌های همگام‌شده ارائه می‌دهد.

## پروژه‌ها

- `CatalogService.Api`
- `CatalogService.Application`
- `CatalogService.Domain`
- `CatalogService.Infrastructure`
- `CatalogService.Infrastructure.SepidarRest`
- `CatalogService.Infrastructure.SepidarDB`

## مشخصات اجرا

- پورت پیش‌فرض: `5267`
- پیشوند API: `v1/api`
- آدرس Swagger: `/swagger/index.html`
- درخواست‌های احراز هویت‌شدهٔ کاتالوگ به سپیدار timeout صدوبیست‌ثانیه‌ای دارند، چون فید کالاهای سپیدار گاهی کند است.

## کلیدهای مهم محیطی (`CatalogService.Api/.env`)

- `ASPNETCORE_URLS`
- `ASPNETCORE_ENVIRONMENT`
- `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`
- `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`
- `SEPIDAR_BASE_URL` (فقط fallback سازگاری)
- `IDENTITY_BASE_URL` (فقط fallback سازگاری)
- `CATALOG_APP_VERSION`

مقادیر runtime حساس (SQL Server، Redis، RabbitMQ، JWT، ServiceAuth، MinIO، EventAuth) باید در providerهای متمرکز provision شوند و از طریق `AddConfigLoaderExtension(...)` بارگذاری شوند.

تنظیمات retry برای SepidarDB (در حالت `ServiceProvider:DefaultProvider=SepidarDB`) در `CatalogService.Api/appsettings.json` قرار دارد:

- `SepidarDb:Retry:RetryDelaySeconds`
- `SepidarDb:Retry:LogEveryAttempts`

## انتشار ایونت CDC

- mappingهای CT برای `INV.Item` و `INV.ItemStockSummary` مستقل از provider ثبت می‌شوند.
- وقتی `ServiceProvider:DefaultProvider=SepidarDB` و `CT:Enabled=true` باشد، CatalogService با SQL Server Change Tracking ایونت‌های تغییر محصول را روی EventBus (RabbitMQ) منتشر می‌کند. در حالت `SepidarRest`، CT اصلاً ثبت یا اجرا نمی‌شود.
- CT فقط نسخه و مقدار فعلی رکورد را می‌خواند و هرگز SQL Server CDC یا jobهای capture آن را فعال نمی‌کند.
- SQL Server Express مستقیماً توسط CT پشتیبانی می‌شود و به SQL Server Agent نیاز ندارد.
- CatalogService برای این جریان هیچ فراخوانی مستقیم به سرویس خارجی انجام نمی‌دهد.
- ایونت‌های منتشرشونده:
  - `CatalogProductCreatedIntegrationEvent`
  - `CatalogProductUpdatedIntegrationEvent`
  - `CatalogProductBecameAvailableIntegrationEvent`
- payload ایونت شامل `ImageUrl` اختیاری است (اولین URL تصویر resolve‌شده محصول از MinIO).
- DLL قرارداد ایونت متعلق به خود کاتالوگ است: `CatalogService/CatalogService.Contracts`

## اندپوینت‌های محصول

- `GET /v1/api/Product`
  - دریافت صفحه‌بندی‌شده محصولات با فیلتر و مرتب‌سازی.
  - بدون فیلتر ضمنی `IsActive`/`IsSellable`/`ItemType` کل کاتالوگ برگردانده می‌شود.
  - کالاهای بدون قیمت با `Prices` خالی و `MinPrice`/`MaxPrice` برابر `null` برگردانده می‌شوند.

  - هنگام نبودن ورودی cache رسانه، تصاویر موجود محصول در MinIO را resolve می‌کند تا کارت‌های لیست تصویر را نمایش دهند.
- `GET /v1/api/Product/{id}`
  - دریافت محصول بر اساس شناسه بیزنسی.
- `GET /v1/api/Product/ByCode/{code}`
  - دریافت محصول بر اساس کد کالا.
- `GET /v1/api/Product/WithoutImageExcel`
  - اندپوینت گزارش‌گیری async برای کالاهایی که تصویر قابل نمایش ندارند.
  - بدون `trackId`: اگر job فعال باشد وضعیت `pending` برمی‌گردد؛ اگر فعال نباشد job جدید شروع می‌شود و `trackId` برمی‌گردد.
  - با `trackId`: وضعیت (`pending` | `success` | `failed`) به‌همراه پیام انسانی و در صورت آماده بودن لینک دانلود برمی‌گردد.
  - `GET /v1/api/Product/WithoutImageExcel/Download/{trackId}` فایل `.xls` آماده‌شده را دانلود می‌کند.
  - با policy `CatalogServiceAccess` محافظت می‌شود.
  - پیاده‌سازی آن cache-first است و resolve خارجی تصاویر در پس‌زمینه برای همه کاندیدها انجام می‌شود.
  - ستون‌های خروجی:
    - نام کالا
    - کد کالا
    - موجودی کالا
    - تعداد تصاویر کالا

## بیلد

```bash
dotnet build CatalogService/CatalogService.Api/CatalogService.Api.csproj
```

## اجرا

```bash
dotnet run --project CatalogService/CatalogService.Api/CatalogService.Api.csproj
```

## Purpose

این سند راهنمای عملیاتی و یکپارچه‌سازی `CatalogService` را ارائه می‌کند.

## Scope

- نمای کلی رفتار سرویس
- راهنمای پیکربندی و استفاده
- مرجع اعتبارسنجی و رفع اشکال

## Prerequisites

- وابستگی‌های اجرایی موردنیاز نصب شده باشند
- متغیرهای محیطی موردنیاز تنظیم شده باشند
- دسترسی لازم به سرویس‌های وابسته موجود باشد

## Configuration

- از بخش‌های پیکربندی موجود در همین فایل به‌عنوان مرجع اصلی استفاده کنید
- secretها را فقط در environment variable نگه دارید

## Run / Usage

- از دستورات اجرا و مثال‌های همین فایل استفاده کنید

## Validation / Verification

- جریان‌های مستندشده را با پیاده‌سازی فعلی و `scripts/docs/audit.sh` اعتبارسنجی کنید

## Troubleshooting

- ابتدا لاگ سرویس، مقادیر کانفیگ و دسترسی به وابستگی‌ها را بررسی کنید

## Change Log
- 2026-05-14: سیاست انتظار/تلاش مجدد برای SepidarDB اضافه شد تا عملیات کاتالوگ در قطعی‌های موقت پایدار بماند.
- 2026-05-12: کوئری‌های محصول اکنون کل کاتالوگ را برمی‌گردانند؛ فیلترهای ضمنی حذف شده و کالاهای بدون قیمت هم شامل می‌شوند.
- 2026-04-14: افزودن انتشار ایونت CDC برای تغییرات ویرایش محصول (`CatalogProductUpdatedIntegrationEvent`).

- 2026-09-01: resolve تصاویر محصول در cache miss برای خواندن صفحه‌بندی‌شده اضافه شد؛ نسخه CatalogService به `1.2.29` افزایش یافت.
- 2026-04-06: افزودن `ImageUrl` اختیاری به ایونت‌های CDC محصول با استفاده از resolve تصویر از MinIO.
- 2026-03-29: سکشن‌های استاندارد برای هم‌راستایی با حاکمیت مستندسازی اضافه شد.

## Ownership

- تیم CatalogService
