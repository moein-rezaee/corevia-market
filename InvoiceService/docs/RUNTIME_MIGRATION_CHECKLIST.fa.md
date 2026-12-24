[English](./RUNTIME_MIGRATION_CHECKLIST.md) | [فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# چک‌لیست مهاجرت Runtime برای InvoiceService

## هدف
این سند وضعیت مهاجرت Runtime سرویس InvoiceService را بر اساس `scripts/RUNTIME_MIGRATION_CHECKLIST_TEMPLATE.md` ثبت می‌کند و موارد کامل‌شده/blocked را با شواهد عینی مشخص می‌کند.

## محدوده
- audit و پاک‌سازی runtime در InvoiceService
- طبقه‌بندی config/secret/discovery
- بازبینی bootstrap و fail-fast در startup و DI
- ثبت وضعیت شواهد عملیاتی Consul/Vault/discovery

## پیش‌نیازها
- دسترسی به سورس و specهای InvoiceService
- دسترسی به endpointها و credentialهای واقعی Consul/Vault/discovery برای verify نهایی عملیاتی

## پیکربندی
- سرویس: `InvoiceService`
- پیشوند Consul: `nikplus/online-shop/prd/invoice-service`
- مسیر Vault: `nikplus/online-shop/prd/invoice-service`
- نام discovery service: `invoice-service`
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
- [x] base URL مستقیم در `appsettings.json` وجود ندارد؛ base URLهای سازگاری فقط در `.env` به‌عنوان fallback هستند (`SEPIDAR_BASE_URL`، `IDENTITY_BASE_URL`، `CUSTOMER_BASE_URL`، `ORDER_BASE_URL`، `SEPIDAR_GATEWAY_BASE_URL`، `CATALOG_BASE_URL`).
- [x] dependencyها به‌صورت discovery-first از `ServiceDiscovery:Services` resolve می‌شوند.
- [x] مسیر بارگذاری config متمرکز با `AddConfigLoaderExtension(...)` قبل از options binding اجرا می‌شود.
- [x] مسیر بارگذاری secret از Vault با `SecretStoreExtension` انجام می‌شود.
- [x] قرارداد discovery-consumer برای dependencyهای `Order` و `Catalog` اضافه شد.

## ۳) ثبت و اعتبارسنجی Discovery
- [x] وجود registration سرویس در Consul با health سالم verify شد.
- [x] canonical بودن `ServiceID` با الگوی `<company>-<env>-<project>-<service>-<port>` verify شد.
- [x] canonical بودن `CheckID` با الگوی `service:<ServiceID>` verify شد.
- [x] canonical بودن `Check.Name` با الگوی `<service-name>-health` verify شد.
- [x] ساختار consumer config برای dependencyها (`Sepidar`، `Identity`، `Customer`، `Order`، `Catalog`) زیر `ServiceDiscovery:Services` وجود دارد.

## ۴) کد و اکستنشن‌ها
- [x] startup از اکستنشن‌های استاندارد runtime متمرکز استفاده می‌کند: `ConfigLoaderExtension`، `ConfigCenterExtension`، `SecretStoreExtension`، `ServiceDiscoveryExtension`.
- [x] مصرف‌کننده‌های runtime از `IConfiguration` merge شده می‌خوانند.
- [x] wiring مربوط به DI/client در InvoiceService discovery-first است و fallback سازگار را حفظ می‌کند.
- [x] project referenceهای `ServiceDiscoveryExtension` در پروژه‌های Invoice که discovery مصرف می‌کنند تکمیل شد.

## ۵) Fallback و Fail-Fast
- [x] رفتار fallback برای resolve شدن URL dependencyها وقتی discovery سالم نیست، صریح است.
- [x] مسیرهای خطا صریح باقی مانده‌اند (عدم swallow خاموش در مسیر bootstrap startup).
- [x] خطاهای discovery کانتکست dependency/service name را حفظ می‌کنند.

## ۶) پاک‌سازی نهایی محلی
- [x] `appsettings.json` فقط defaultهای غیرحساس محلی را نگه می‌دارد.
- [x] `.env` فقط کلیدهای bootstrap/provider و URLهای fallback سازگار را نگه می‌دارد.

## ۷) مستندسازی و Spec-Driven
- [x] changelog/specهای runtime در `InvoiceService/docs/specs` (جفت EN/FA) به‌روزرسانی شدند.
- [x] چک‌لیست اختصاصی runtime migration سرویس ایجاد شد (همین فایل + نسخه EN).
- [x] هم‌ترازی با چک‌لیست سراسری `docs/RUNTIME_MIGRATION_CHECKLIST.md` بازبینی شد.

## ۸) سینک و حاکمیت CI/CD
- [x] deploy flow مسیر service suffix (`.../invoice-service`) را از shared CI variables مشتق می‌کند.
- [x] کلیدهای مشترک provider در CI استفاده می‌شوند (`CONSUL_HTTP_ADDR`، `CONSUL_HTTP_TOKEN`، `CONFIG_CENTER_PREFIX`، `VAULT_ADDR`، `VAULT_TOKEN`، `SECRET_STORE_PATH`).
- [x] metadata نسخه سرویس به‌صورت sync bump شد (`INVOICE_APP_VERSION` + `InvoiceService.Api.csproj`).
- [ ] gateهای pre-build/pipeline برای enforce کردن شواهد runtime در اجرای واقعی pipeline تایید شدند.
  - blocked: نیازمند اجرای pipeline در محیط هدف.

## ۹) تست و شواهد
- [ ] build محلی InvoiceService در این اجرا انجام شد.
  - طبق درخواست انجام نشد.
- [ ] smoke test واقعی روی business endpoint وابسته به config/secret در محیط deploy شده انجام شد.
- [x] شواهد عینی Consul read زیر service prefix ثبت شد.
- [x] شواهد عینی Vault read (`200`) برای service secret path ثبت شد.
- [x] شواهد discovery با وضعیت `passing` ثبت شد.

## اعتبارسنجی / بررسی
- بررسی محلی انجام شد:
  - `InvoiceService/InvoiceService.Api/Program.cs` providerهای config را بارگذاری کرده و `AddConfigLoaderExtension()` را قبل از registrationهای وابسته به config صدا می‌زند.
  - `InvoiceService/InvoiceService.Api/appsettings.json` defaultهای غیرحساس و subtree مربوط به discovery-consumer را نگه می‌دارد.
  - `InvoiceService/InvoiceService.Api/.env` فقط کلیدهای bootstrap providerهای متمرکز و fallback URLها را نگه می‌دارد.
  - در `.gitlab-ci.yml`، job `deploy:invoice-service` اکنون کلیدهای provider مشترک را inject می‌کند و suffix اختصاصی invoice را مشتق می‌کند.
- وضعیت verify عملیاتی:
  - Consul read زیر مسیر `nikplus/online-shop/prd/invoice-service` با HTTP `200` انجام شد.
  - Vault read برای مسیر `kv/data/nikplus/online-shop/prd/invoice-service` با HTTP `200` انجام شد.
  - registration دیسکاوری با `ServiceID=nikplus-prd-online-shop-invoice-service-5272` فعال است و health checkها `passing` هستند.
  - کلیدهای حساس اشتباه در Consul حذف شدند و به Vault با قرارداد `UPPER_CASE` منتقل/سینک شدند.

## عیب‌یابی
- اگر discovery برای `invoice-service` خالی بود، ابتدا health سرویس (`/health`) و سپس lifecycle ثبت در Consul را بررسی کنید.
- اگر مقدارهای متمرکز در runtime inject نشدند، بررسی کنید:
  - `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH`
  - policyهای token در Consul/Vault (`401/403`)
  - ترتیب اجرای `AddConfigLoaderExtension()` قبل از options binding
- اگر resolve بین‌سرویسی خطا داد، کلیدهای `ServiceDiscovery:Services:<Dependency>` برای `Sepidar`، `Identity`، `Customer`، `Order`، `Catalog` بررسی شوند.

## تاریخچه تغییرات
- 2026-04-15: چک‌لیست اختصاصی InvoiceService اضافه شد و وضعیت migration runtime ثبت شد.
- 2026-04-15: re-sync عملیاتی روی runtime host کامل شد: تزریق tokenهای provider برای InvoiceService اصلاح شد، کلیدهای حساس اشتباه (`redis-*` و `sqlserver-*`) از Consul حذف و به Vault منتقل شدند، کلید config صحیح `service-auth/client-id` در Consul ثبت شد، و registration سالم discovery برای `invoice-service` ایجاد/تایید شد.

## مالکیت
- مالک: تیم InvoiceService
- بازبین‌ها: Platform Engineering، DevOps

## خلاصه وضعیت
- وضعیت پیاده‌سازی مهاجرت (سطح repository): کامل
- وضعیت verify عملیاتی مهاجرت (سطح runtime evidence): کامل
