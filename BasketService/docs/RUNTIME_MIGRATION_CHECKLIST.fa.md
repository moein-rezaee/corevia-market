[English](./RUNTIME_MIGRATION_CHECKLIST.md) | [فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# چک‌لیست مهاجرت Runtime برای BasketService

## هدف
ثبت وضعیت migration runtime سرویس BasketService بر اساس قرارداد runtime متمرکز و ثبت شواهد verify.

## پیکربندی
- سرویس: `BasketService`
- پیشوند Consul: `nikplus/online-shop/prd/basket-service`
- مسیر Vault: `nikplus/online-shop/prd/basket-service`
- نام discovery service: `basket-service`
- health endpoint: `/health`

## وضعیت چک‌لیست مهاجرت Runtime

## ۱) پاک‌سازی و طبقه‌بندی
- [x] `appsettings.json`، `.env` واقعی، `docker-compose.yml`، `Program.cs` و option classها بررسی شدند.
- [x] keyهای runtime تکراری بین local config و providerهای متمرکز حذف/کنترل شدند.
- [x] طبقه‌بندی مقادیر runtime انجام شد:
  - [x] config غیرحساس -> Consul
  - [x] secret -> Vault
  - [x] metadata مربوط به discovery -> registration عملیاتی در Consul

## ۲) انتقال و استانداردسازی
- [x] bootstrap با `AddConfigLoaderExtension(...)` قبل از registrationهای وابسته به config اجرا می‌شود.
- [x] dependencyهای discovery زیر `ServiceDiscovery:Services` تعریف شده‌اند (`Identity`، `Catalog`، `Customer`، `Order`، `Payment`).
- [x] `BaseUrl`های مستقیم وابستگی‌های داخلی از `appsettings.json` حذف شدند.
- [x] fallback سازگار فقط در `.env` نگه داشته شد (`CATALOG_BASE_URL`، `CUSTOMER_BASE_URL`، `ORDER_BASE_URL`، `PAYMENT_BASE_URL`، `IDENTITY_BASE_URL`).
- [x] زیرساخت Basket از helper مشترک `ResolveBaseUrlOrThrow` استفاده می‌کند و resolver محلی حذف شده است.

## ۳) Wiring کد و پروژه
- [x] referenceهای لازم `ServiceDiscoveryExtension` در Basket API/Infrastructure اضافه شدند.
- [x] bump نسخه sync شد (`BASKET_APP_VERSION=1.1.49` و نسخه `BasketService.Api.csproj` برابر `1.1.49`).

## ۴) سینک روی Runtime Host
- [x] `.env`های deploy شده Basket شامل key/tokenهای معتبر provider متمرکز هستند.
- [x] Consul app-config زیر prefix سرویس Basket به‌صورت کامل sync است (شامل subtree `Swagger` و `ServiceDiscovery:Services`).
- [x] مسیر Vault با inventory secretهای runtime سرویس Basket sync است (به‌جز کلیدهای `*_BASE_URL` برای dependencyهای discovery-managed).
- [ ] registration سرویس Basket در discovery با شناسه canonical و health `passing` تایید شده است.
  - blocked: تگ image موجود روی سرور (`1.1.47`) در startup crash می‌کند و health `passing` نمی‌شود؛ تگ جدیدتر با wiring اصلاح‌شده هنوز در registry موجود نیست.

## ۵) تست و شواهد
- [ ] build محلی در این اجرا انجام شد.
  - طبق درخواست انجام نشد.
- [ ] smoke test واقعی روی endpoint وابسته به config/secret انجام شد.
  - در این اجرا انجام نشد.
- [x] شواهد عینی Consul read زیر service prefix ثبت شد.
- [x] شواهد عینی Vault read (`200`) برای service secret path ثبت شد.
- [ ] شواهد discovery با وضعیت `passing` ثبت شد.
  - blocked به‌دلیل مشکل image runtime (restart loop روی `1.1.47`).

## خلاصه وضعیت
- وضعیت پیاده‌سازی migration (سطح repository): در حال تکمیل
- وضعیت verify عملیاتی migration (سطح runtime evidence): blocked (نیازمند image قابل deploy با wiring اصلاح‌شده discovery).
