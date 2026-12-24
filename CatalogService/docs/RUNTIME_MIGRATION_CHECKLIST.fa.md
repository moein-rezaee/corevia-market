[English](./RUNTIME_MIGRATION_CHECKLIST.md) | [فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# چک‌لیست مهاجرت Runtime برای CatalogService

## هدف
ثبت وضعیت مهاجرت Runtime سرویس CatalogService بر اساس `scripts/RUNTIME_MIGRATION_CHECKLIST_TEMPLATE.md` و تفکیک موارد کامل‌شده از موارد blocked.

## محدوده
- مهاجرت config/secret/discovery در CatalogService
- پاک‌سازی فایل‌های محلی (`.env`، `appsettings.json`، wiring استقرار)
- verify عملیاتی در محیط هدف

## پیکربندی
- سرویس: `CatalogService`
- پیشوند Consul: `nikplus/online-shop/prd/catalog-service`
- مسیر Vault: `nikplus/online-shop/prd/catalog-service`
- نام discovery service: `catalog-service`
- health endpoint: `/health`

## وضعیت چک‌لیست مهاجرت Runtime

## ۱) پاک‌سازی و طبقه‌بندی
- [x] `appsettings.json`، `.env` واقعی، `docker-compose.yml`، `Program.cs` و option classها بررسی شدند.
- [x] `.env` ریپو به کلیدهای bootstrap/provider + URLهای fallback سازگاری تبدیل شد.
- [x] طبقه‌بندی مقادیر runtime انجام شد:
  - [x] config غیرحساس -> Consul
  - [x] secret -> Vault
  - [x] metadata مربوط به discovery -> registration/checkهای Consul discovery

## ۲) انتقال و استانداردسازی
- [x] defaultهای `ServiceDiscovery:Services` برای `Sepidar` و `Identity` در appsettings اضافه شد.
- [x] Base URL مستقیم فقط به‌عنوان fallback سازگاری نگه داشته شد (`SEPIDAR_BASE_URL`، `IDENTITY_BASE_URL`).
- [x] در startup، `AddConfigLoaderExtension(...)` قبل از registrationهای وابسته به config باقی ماند.
- [x] deploy pipeline طوری به‌روزرسانی شد که shared provider keyها را inject کند و suffix مخصوص کاتالوگ را برای Consul/Vault مشتق کند.
- [x] وجود non-sensitive keyهای لازم زیر prefix واقعی Consul تایید شد.

## ۳) ثبت و اعتبارسنجی Discovery
- [x] وجود registration سرویس در Consul با health `passing` تایید شد.
- [x] canonical بودن `ServiceID` با الگوی `<company>-<env>-<project>-<service>-<port>` تایید شد.
- [x] canonical بودن `CheckID` با الگوی `service:<ServiceID>` تایید شد.
- [x] canonical بودن `Check.Name` با الگوی `<service-name>-health` تایید شد.
- [x] نبود registration تکراری برای `catalog-service` تایید شد.

## ۴) کد و اکستنشن‌ها
- [x] در startup API از `AddConfigLoaderExtension(...)` قبل از options binding استفاده می‌شود.
- [x] از `ServiceDiscoveryExtension` و resolve discovery-first برای upstream (`ResolveBaseUrlOrThrow`) استفاده می‌شود.
- [x] fallback سازگاری با URL مستقیم برای outage موقت provider/discovery حفظ شده است.

## ۵) Fallback و Fail-Fast
- [x] resolve وابستگی‌ها در runtime به‌صورت discovery-first با fallback صریح است.
- [x] pipeline مربوط به `Logging` و `ErrorHandling` مشترک در startup فعال است.
- [x] خوانایی providerها با runtime token برای CatalogService تایید شد.

## ۶) پاک‌سازی نهایی محلی
- [x] `.env` ریپو به bootstrap/provider + fallback + version محدود شد.
- [x] `appsettings.json` فقط defaultهای غیرحساس را نگه می‌دارد.

## ۷) مستندسازی و Spec-Driven
- [x] چک‌لیست runtime migration اختصاصی CatalogService (EN/FA) اضافه شد.
- [x] قرارداد environment در README (EN/FA) با مدل runtime متمرکز هم‌راستا شد.
- [x] changelog سرویس (EN/FA) برای پیشرفت migration به‌روزرسانی شد.

## ۸) سینک و حاکمیت CI/CD
- [x] deploy job اکنون shared provider variableها را inject می‌کند و suffix `.../catalog-service` را مشتق می‌کند.
- [ ] enforce شدن شواهد runtime در اجرای واقعی pipeline تایید شد.

## ۹) تست و شواهد
- [ ] build محلی در این اجرا انجام شد.
- [x] بررسی endpoint ریشه سرویس از داخل کانتینر موفق بود (`200` و نسخه مشاهده شد).
- [x] بررسی health endpoint از داخل کانتینر موفق بود (`200`).
- [x] شواهد موفق Consul KV (`200`) برای prefix کاتالوگ ثبت شد.
- [x] شواهد موفق Vault read (`200`) ثبت شد.
- [x] شواهد discovery passing ثبت شد.

## شواهد اعتبارسنجی (UTC 2026-04-14)
- `GET http://localhost:5267/` از داخل کانتینر `catalog-service`: `200`.
- `GET http://localhost:5267/health` از داخل کانتینر `catalog-service`: `200`.
- Consul KV برای `nikplus/online-shop/prd/catalog-service`: `200` (پس از provisioning تعداد 30 کلید مشاهده شد).
- Vault read برای `kv/data/nikplus/online-shop/prd/catalog-service`: `200`.
- query passing مربوط به discovery برای `catalog-service`: `200` با `count=1`.
- شناسه‌های canonical مربوط به discovery:
  - `ServiceID=nikplus-prd-online-shop-catalog-service-5267`
  - `CheckID=service:nikplus-prd-online-shop-catalog-service-5267`
  - `Check.Name=catalog-service-health`
- ممیزی کلیدهای base-url در Consul prefix کاتالوگ:
  - تعداد کلیدهای `base-url/baseurl`: `0` (پس از حذف `product-media-public-base-url` از app-config Consul).

## تاریخچه تغییرات
- 2026-04-14: اولین نسخه چک‌لیست runtime migration اختصاصی CatalogService همراه با ویرایش‌های ریپویی و snapshot شواهد runtime اضافه شد.
- 2026-04-14: provisioning عملیاتی Consul/Vault/discovery روی سرور تکمیل شد و شواهد passing در چک‌لیست ثبت شد.

## خلاصه وضعیت
- وضعیت پیاده‌سازی migration در ریپو: کامل
- وضعیت verify عملیاتی runtime: کامل (اجرای pipeline و build محلی در این run هنوز انجام نشده)
