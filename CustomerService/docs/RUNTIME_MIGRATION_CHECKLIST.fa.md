[English](./RUNTIME_MIGRATION_CHECKLIST.md) | [فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# چک‌لیست مهاجرت Runtime برای CustomerService

## هدف
این سند وضعیت مهاجرت Runtime سرویس CustomerService را بر اساس `scripts/RUNTIME_MIGRATION_CHECKLIST_TEMPLATE.md` ثبت می‌کند و مشخص می‌کند کدام موارد کامل شده و کدام موارد به‌دلیل نبود دسترسی runtime هنوز blocked هستند.

## محدوده
- audit و پاک‌سازی runtime در CustomerService
- طبقه‌بندی config/secret/discovery
- بازبینی bootstrap و fail-fast در startup و DI
- ثبت وضعیت شواهد عملیاتی Consul/Vault/discovery

## پیش‌نیازها
- دسترسی به سورس و specهای CustomerService
- دسترسی به Consul/Vault/discovery واقعی برای verify نهایی عملیاتی

## پیکربندی
- سرویس: `CustomerService`
- پیشوند Consul: `nikplus/online-shop/prd/customer-service`
- مسیر Vault: `nikplus/online-shop/prd/customer-service`
- نام discovery service: `customer-service`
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
- [x] base URL مستقیم در `appsettings.json` وجود ندارد؛ base URLهای سازگاری فقط در `.env` به‌عنوان fallback هستند (`SEPIDAR_BASE_URL`، `IDENTITY_BASE_URL`).
- [x] dependencyها به‌صورت discovery-first از `ServiceDiscovery:Services` resolve می‌شوند.
- [x] مسیر بارگذاری config متمرکز با `AddConfigLoaderExtension(...)` قبل از options binding اجرا می‌شود.
- [x] مسیر بارگذاری secret از Vault با `SecretStoreExtension` انجام می‌شود.
- [x] ارتباط سرویس‌ها discovery-first است و fallback فقط وقتی discovery endpoint سالم برنگرداند فعال می‌شود.
- [x] نبود کلیدهای اشتباه/اضافی در Consul/Vault واقعی برای این سرویس verify شد.

## ۳) ثبت و اعتبارسنجی Discovery
- [x] وجود registration سرویس در Consul با health سالم verify شد.
- [x] canonical بودن `ServiceID` با الگوی `<company>-<env>-<project>-<service>-<port>` verify شد.
- [x] canonical بودن `CheckID` با الگوی `service:<ServiceID>` verify شد.
- [ ] canonical بودن `Check.Name` با الگوی `<service-name>-health` verify شد.
  - مقدار مشاهده‌شده: `Service 'customer-service' check`
- [x] نبود registration تکراری برای `customer-service` verify شد.
- [x] ساختار consumer config برای dependencyها (`Sepidar` و `Identity`) زیر `ServiceDiscovery:Services` وجود دارد.
- [x] نبود base URL مستقیم در Consul/Vault واقعی (به‌جز fallback قراردادی) verify شد.

## ۴) کد و اکستنشن‌ها
- [x] startup از اکستنشن‌های استاندارد runtime متمرکز استفاده می‌کند: `ConfigLoaderExtension`، `ConfigCenterExtension`، `SecretStoreExtension`، `ServiceDiscoveryExtension`.
- [x] مصرف‌کننده‌های runtime از `IConfiguration` merge شده می‌خوانند.
- [x] wiring مربوط به DI/client در CustomerService discovery-first است و fallback سازگار را حفظ می‌کند.
- [x] یکپارچگی startup در سطح کد/کانفیگ حفظ شده است.

## ۵) Fallback و Fail-Fast
- [x] رفتار fallback صریح است و در لاگ‌ها قابل مشاهده است.
- [x] مسیرهای خطا با `Logging` و `ErrorHandling` مشترک یکپارچه هستند.
- [x] پیام‌های fallback discovery کانتکست dependency/service name را دارند.

## ۶) پاک‌سازی نهایی محلی
- [x] `appsettings.json` فقط defaultهای غیرحساس محلی را نگه می‌دارد.
- [x] `.env` فقط کلیدهای bootstrap/provider و URLهای fallback سازگار را نگه می‌دارد.

## ۷) مستندسازی و Spec-Driven
- [x] specهای runtime migration در `CustomerService/docs/specs` (جفت EN/FA) وجود دارند و به‌روز هستند.
- [x] چک‌لیست اختصاصی runtime migration سرویس ایجاد شد (همین فایل + نسخه EN).
- [x] هم‌ترازی با چک‌لیست سراسری `docs/RUNTIME_MIGRATION_CHECKLIST.md` بازبینی شد.

## ۸) سینک و حاکمیت CI/CD
- [x] deploy flow مسیر service suffix (`.../customer-service`) را از shared CI variables مشتق می‌کند.
- [x] کلیدهای مشترک provider در CI استفاده می‌شوند (`CONSUL_HTTP_ADDR`، `CONSUL_HTTP_TOKEN`، `CONFIG_CENTER_PREFIX`، `VAULT_ADDR`، `VAULT_TOKEN`، `SECRET_STORE_PATH`).
- [ ] gateهای pre-build/pipeline برای enforce کردن شواهد runtime در اجرای واقعی pipeline تایید شدند.
  - blocked: نیازمند اجرای pipeline در محیط هدف.

## ۹) تست و شواهد
- [ ] build محلی CustomerService در این اجرا انجام شد.
- [ ] smoke test واقعی روی business endpoint وابسته به config/secret در محیط deploy شده انجام شد.
- [x] شواهد عینی Consul read، Vault read (`200`) و discovery `passing` ثبت شد.
- [x] شواهد عینی canonical بودن `ServiceID` و `CheckID` در Consul ثبت شد.

## اعتبارسنجی / بررسی
- بررسی محلی انجام شد:
  - `CustomerService/CustomerService.Api/Program.cs` providerهای پایه را لود می‌کند، `AddConfigLoaderExtension()` را early صدا می‌زند، سپس registrationهای وابسته به config را انجام می‌دهد.
  - `CustomerService/CustomerService.Api/appsettings.json` defaultهای غیرحساس و subtree مربوط به discovery-consumer را نگه می‌دارد.
  - `CustomerService/CustomerService.Api/.env` کلیدهای bootstrap providerهای متمرکز و نسخه سرویس را نگه می‌دارد.
  - `CustomerService/docker-compose.yml` health check را روی `/health` نگه می‌دارد.
- وضعیت verify عملیاتی:
  - از طریق SSH در تاریخ `2026-04-14` و با دسترسی localhost روی runtime host تکمیل شد (برای دسترسی DNS providerها، queryهای Consul/Vault از داخل کانتینر `customer-service` اجرا شد).
  - آیتم non-compliant باقی‌مانده: مقدار discovery `Check.Name` برابر `Service 'customer-service' check` است و باید به `customer-service-health` نرمال شود.

## عیب‌یابی
- اگر مقدارهای متمرکز در runtime inject نشدند، بررسی کنید:
  - `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH`
  - policyهای token در Consul/Vault (`401/403`)
  - ترتیب اجرای `AddConfigLoaderExtension()` قبل از options binding
- اگر discovery resolve نشد، بررسی کنید:
  - `ServiceDiscovery:Services:Sepidar` و `ServiceDiscovery:Services:Identity`
  - وضعیت health registration در Consul
  - وجود URL fallback فقط برای مسیرهای سازگاری

## تاریخچه تغییرات
- 2026-04-14: چک‌لیست اختصاصی CustomerService با وضعیت صریح complete/blocked بر اساس شواهد فعلی محلی/عملیاتی اضافه شد.
- 2026-04-14: شواهد واقعی runtime با SSH (Consul read، Vault `200`، discovery passing، `ServiceID`/`CheckID` canonical) جمع‌آوری و وضعیت چک‌لیست به‌روزرسانی شد.
- 2026-04-14: gap باقی‌مانده نام‌گذاری discovery برای `Check.Name` ثبت شد (`Service 'customer-service' check` در مقابل `customer-service-health`).

## مالکیت
- مالک: تیم CustomerService
- بازبین‌ها: Platform Engineering، DevOps

## خلاصه وضعیت
- وضعیت پیاده‌سازی مهاجرت (سطح repository): کامل
- وضعیت verify عملیاتی مهاجرت (سطح runtime evidence): کامل به‌جز نرمال‌سازی discovery `Check.Name`
