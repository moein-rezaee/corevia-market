[English](./RUNTIME_MIGRATION_CHECKLIST.md) | [فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# چک‌لیست مهاجرت Runtime برای OrderService

## هدف
این سند وضعیت مهاجرت Runtime سرویس OrderService را بر اساس `scripts/RUNTIME_MIGRATION_CHECKLIST_TEMPLATE.md` ثبت می‌کند و موارد کامل‌شده/blocked را با شواهد عینی مشخص می‌کند.

## محدوده
- audit و پاک‌سازی runtime در OrderService
- طبقه‌بندی config/secret/discovery
- بازبینی bootstrap و fail-fast در startup و DI
- ثبت وضعیت شواهد عملیاتی Consul/Vault/discovery

## پیش‌نیازها
- دسترسی به سورس و specهای OrderService
- دسترسی به endpointها و credentialهای واقعی Consul/Vault/discovery برای verify نهایی عملیاتی

## پیکربندی
- سرویس: `OrderService`
- پیشوند Consul: `nikplus/online-shop/prd/order-service`
- مسیر Vault: `nikplus/online-shop/prd/order-service`
- نام discovery service: `order-service`
- health endpoint: `/health`

## وضعیت چک‌لیست مهاجرت Runtime

## ۱) پاک‌سازی و طبقه‌بندی
- [x] `appsettings.json`، `.env` واقعی، `docker-compose.yml`، `Program.cs` و option classها بررسی شدند.
- [x] کلیدهای بلااستفاده/تکراری/مرده از `.env` حذف شدند (فایل bootstrap محور باقی ماند).
- [x] طبقه‌بندی مقادیر runtime انجام شد:
  - [x] config غیرحساس -> Consul
  - [x] secret -> Vault
  - [x] metadata مربوط به discovery -> registration عملیاتی در Consul

## ۲) انتقال و استانداردسازی
- [x] config غیرحساس بر اساس قرارداد به Consul نگاشت شده است.
- [x] base URL مستقیم در `appsettings.json` وجود ندارد؛ base URLهای سازگاری فقط در `.env` به‌عنوان fallback هستند (`SEPIDAR_BASE_URL`، `IDENTITY_BASE_URL`، `CUSTOMER_BASE_URL`، `CATALOG_BASE_URL`).
- [x] dependencyها به‌صورت discovery-first از `ServiceDiscovery:Services` resolve می‌شوند.
- [x] مسیر بارگذاری config متمرکز با `AddConfigLoaderExtension(...)` قبل از options binding اجرا می‌شود.
- [x] مسیر بارگذاری secret از Vault با `SecretStoreExtension` انجام می‌شود.
- [x] ارتباط سرویس‌ها discovery-first است و fallback فقط وقتی discovery endpoint سالم برنگرداند فعال می‌شود.
- [x] قرارداد `ServiceDiscovery:Services:Catalog` به defaultهای محلی runtime اضافه شد.
- [x] secret keyهای env-style مصرفی runtime در Vault سینک شدند (`RABBITMQ_*`، `REDIS_*`، `SQLSERVER_*`، `SERVICE_AUTH_CLIENT_*`).

## ۳) ثبت و اعتبارسنجی Discovery
- [ ] وجود registration سرویس در Consul با health سالم verify شد.
  - blocked: برای `order-service` هیچ registration سالم/active در Consul یافت نشد.
- [ ] canonical بودن `ServiceID` با الگوی `<company>-<env>-<project>-<service>-<port>` verify شد.
  - blocked: registration فعالی برای `order-service` وجود ندارد.
- [ ] canonical بودن `CheckID` با الگوی `service:<ServiceID>` verify شد.
  - blocked: registration فعالی برای `order-service` وجود ندارد.
- [ ] canonical بودن `Check.Name` با الگوی `<service-name>-health` verify شد.
  - blocked: registration فعالی برای `order-service` وجود ندارد.
- [x] ساختار consumer config برای dependencyها (`Sepidar`، `Identity`، `Customer`، `Catalog`) زیر `ServiceDiscovery:Services` وجود دارد.

## ۴) کد و اکستنشن‌ها
- [x] startup از اکستنشن‌های استاندارد runtime متمرکز استفاده می‌کند: `ConfigLoaderExtension`، `ConfigCenterExtension`، `SecretStoreExtension`، `ServiceDiscoveryExtension`.
- [x] مصرف‌کننده‌های runtime از `IConfiguration` merge شده می‌خوانند.
- [x] wiring مربوط به DI/client در OrderService discovery-first است و fallback سازگار را حفظ می‌کند.
- [x] رجیستر تکراری `AddEventBusExtension` از startup حذف شد.

## ۵) Fallback و Fail-Fast
- [x] رفتار fallback برای resolve شدن URL dependencyها وقتی discovery سالم نیست، صریح است.
- [x] مسیرهای خطا صریح باقی مانده‌اند (عدم swallow خاموش در مسیر bootstrap startup).
- [x] خطاهای discovery کانتکست dependency/service name را حفظ می‌کنند.

## ۶) پاک‌سازی نهایی محلی
- [x] `appsettings.json` فقط defaultهای غیرحساس محلی را نگه می‌دارد.
- [x] `.env` فقط کلیدهای bootstrap/provider و URLهای fallback سازگار را نگه می‌دارد.

## ۷) مستندسازی و Spec-Driven
- [x] changelog/specهای runtime در `OrderService/docs/specs` (جفت EN/FA) به‌روزرسانی شدند.
- [x] چک‌لیست اختصاصی runtime migration سرویس ایجاد شد (همین فایل + نسخه EN).
- [x] هم‌ترازی با چک‌لیست سراسری `docs/RUNTIME_MIGRATION_CHECKLIST.md` بازبینی شد.

## ۸) سینک و حاکمیت CI/CD
- [x] deploy flow مسیر service suffix (`.../order-service`) را از shared CI variables مشتق می‌کند.
- [x] کلیدهای مشترک provider در CI استفاده می‌شوند (`CONSUL_HTTP_ADDR`، `CONSUL_HTTP_TOKEN`، `CONFIG_CENTER_PREFIX`، `VAULT_ADDR`، `VAULT_TOKEN`، `SECRET_STORE_PATH`).
- [x] metadata نسخه سرویس به‌صورت sync bump شد (`ORDER_APP_VERSION` + `OrderService.Api.csproj`).
- [ ] gateهای pre-build/pipeline برای enforce کردن شواهد runtime در اجرای واقعی pipeline تایید شدند.
  - blocked: نیازمند اجرای pipeline در محیط هدف.

## ۹) تست و شواهد
- [ ] build محلی OrderService در این اجرا انجام شد.
  - طبق درخواست انجام نشد.
- [ ] smoke test واقعی روی business endpoint وابسته به config/secret در محیط deploy شده انجام شد.
  - blocked: سرویس فعلاً healthy نیست.
- [x] شواهد عینی Consul read زیر service prefix ثبت شد.
- [x] شواهد عینی Vault read (`200`) برای service secret path ثبت شد.
- [ ] شواهد discovery با وضعیت `passing` ثبت شد.
  - blocked: فعلاً entry سالمی برای `order-service` وجود ندارد.

## اعتبارسنجی / بررسی
- بررسی محلی انجام شد:
  - `OrderService/OrderService.Api/Program.cs` providerهای config را بارگذاری کرده و `AddConfigLoaderExtension()` را قبل از registrationهای وابسته به config صدا می‌زند.
  - `OrderService/OrderService.Api/appsettings.json` defaultهای غیرحساس و subtree مربوط به discovery-consumer را نگه می‌دارد.
  - `OrderService/OrderService.Api/.env` فقط کلیدهای bootstrap providerهای متمرکز و fallback URLها را نگه می‌دارد.
  - در `.gitlab-ci.yml`، job `deploy:order-service` اکنون کلیدهای provider مشترک را inject می‌کند و suffix اختصاصی order را مشتق می‌کند.
- verify عملیاتی در تاریخ `2026-04-14` با SSH انجام شد:
  - Consul read زیر `nikplus/online-shop/prd/order-service` موفق بود
  - subtree مربوط به consumer dependency برای `Catalog` در Consul provision و verify شد
  - Vault read زیر `nikplus/online-shop/prd/order-service` با `200` موفق بود
  - discovery `passing` برای `order-service` فعلاً موجود نیست (blocked)

## عیب‌یابی
- اگر discovery برای `order-service` همچنان خالی بود، ابتدا health سرویس (`/health`) و سپس lifecycle ثبت در Consul را بررسی کنید.
- اگر startup قبل از registration در loop می‌ماند، دسترس‌پذیری DB host و کلیدهای bootstrap inject شده توسط `.env` و CI deploy sync را بررسی کنید.
- اگر مقدارهای متمرکز در runtime inject نشدند، بررسی کنید:
  - `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH`
  - policyهای token در Consul/Vault (`401/403`)
  - ترتیب اجرای `AddConfigLoaderExtension()` قبل از options binding

## تاریخچه تغییرات
- 2026-04-14: چک‌لیست اختصاصی OrderService اضافه شد و شواهد عملیاتی runtime (Consul read + Vault 200 + وضعیت blocked discovery) ثبت شد.

## مالکیت
- مالک: تیم OrderService
- بازبین‌ها: Platform Engineering، DevOps

## خلاصه وضعیت
- وضعیت پیاده‌سازی مهاجرت (سطح repository): کامل
- وضعیت verify عملیاتی مهاجرت (سطح runtime evidence): ناقص (blocked به‌علت نبود discovery passing)
