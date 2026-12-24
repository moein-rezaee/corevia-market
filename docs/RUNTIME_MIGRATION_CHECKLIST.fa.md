[English](./RUNTIME_MIGRATION_CHECKLIST.md) | [فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# چک‌لیست مهاجرت Runtime

## Purpose
ارائه یک چک‌لیست عملیاتی تکرارپذیر برای مهاجرت runtime یک سرویس به کانفیگ متمرکز از طریق Consul، Vault، `ConfigLoaderExtension` و service discovery در Consul.

## Scope
- مهاجرت runtime config سرویس
- مهاجرت secretها
- مهاجرت registration مربوط به discovery
- cleanup نهایی فایل‌های local و verify نهایی runtime

## Prerequisites
- دسترسی به کد و فایل‌های deployment سرویس هدف
- دسترسی به Consul، Vault و محیط runtime/deployment
- امکان verify کردن runtime token/credentialها و اجرای smoke test سرویس

## Configuration
- تعیین prefix مربوط به Consul برای سرویس
- تعیین path مربوط به Vault برای secretهای سرویس
- تعیین نام سرویس در discovery و health endpoint
- تعیین فایل‌های runtime محلی که باید audit شوند:
  - `appsettings.json`
  - `.env` واقعی
  - `docker-compose.yml`
  - `Program.cs`
  - option classها

## Run / Usage
1. فایل‌های runtime محلی را audit کنید و همه keyهای فعال را لیست کنید.
2. keyهای local بلااستفاده، مرده و duplicate را حذف کنید.
3. هر مقدار باقی‌مانده را دسته‌بندی کنید:
   - config غیرحساس -> Consul
   - secret -> Vault
   - metadataهای discovery/health -> Consul
   - تنظیمات discovery مصرف‌کننده (`ServiceDiscovery:Services:*`) -> app-config سرویس در Consul
4. قرارداد نام‌گذاری را اعمال کنید:
   - مسیر Consul: slash-separated kebab-case زیر prefix سرویس
   - keyهای Vault: با `UPPER_CASE` و single underscore
5. keyهای config در Consul را create/update کنید.
6. keyهای secret در Vault را create/update کنید.
7. registration و metadataهای discovery/health را در Consul create/update کنید.
   - قرارداد canonical شناسه‌های registration را enforce کنید:
     - `ServiceID` باید از الگوی `<company>-<env>-<project>-<service>-<port>` پیروی کند
     - `CheckID` مربوط به HTTP health باید دقیقا `service:<ServiceID>` باشد
     - `Check.Name` مربوط به HTTP health باید الگوی `<service-name>-health` داشته باشد
   - وجود registration تکراری برای یک `ServiceName` مجاز نیست و رکوردهای قدیمی/non-canonical باید deregister شوند
8. برای هر upstream dependency که از discovery resolve می‌شود، کلیدهای `ServiceDiscovery:Services:<Dependency>` را در Consul create/update کنید.
9. consumerهای سرویس را به helper shared مربوط به discovery (`ResolveBaseUrlOrThrow`) منتقل کنید و resolverهای دستی محلی را حذف کنید.
10. مطمئن شوید همه کلیدهای non-sensitive موجود در `appsettings.json` (از جمله subtreeهای عملیاتی/UI مثل `Swagger`) به‌صورت کامل در Consul سینک شده‌اند.
11. مطمئن شوید Vault با inventory کامل کلیدهای runtime/env سرویس (کلیدهایی که سرویس از env/Vault می‌خواند) سینک شده است؛ به‌جز کلیدهای provider/bootstrap transport مثل `CONSUL_*`، `VAULT_*`، `CONFIG_CENTER_PREFIX`، `SECRET_STORE_PATH`، کلید نسخه سرویس، و کلیدهای `*_BASE_URL` مربوط به dependencyهایی که زیر `ServiceDiscovery:Services` مدیریت می‌شوند.
12. قابلیت خواندن providerها و سلامت discovery را با runtime token/credential واقعی verify کنید.
13. قبل از موفق شدن گام‌های 5 تا 12، هیچ تغییری در CI/CD، deploy script یا jobهای تزریق env انجام ندهید.
14. verify کنید که `Program.cs`، `AddConfigLoaderExtension(...)` را قبل از options binding و قبل از registrationهای وابسته به config صدا می‌زند.
15. verify کنید که مقادیر merge شده در `IConfiguration` حاضر هستند.
16. مطمئن شوید failureها explicit، human-readable، با shared `Logging` لاگ‌شده و در صورت نیاز با shared `ErrorHandling` مدیریت می‌شوند.
17. حداقل یک smoke test واقعی روی endpoint وابسته به config/secret اجرا کنید.
18. cleanup نهایی `appsettings.json` و `.env` را انجام دهید.
19. spec/doc/versioning موردنیاز governance پروژه را به‌روزرسانی کنید.

## Validation / Verification
- keyهای config در Consul با runtime token/credential قابل خواندن هستند
- secretهای Vault با runtime token/credential قابل خواندن هستند
- registration مربوط به discovery موجود است و health endpoint سالم است
- شناسه‌های registration در discovery canonical هستند (`ServiceID`) و `CheckID=service:<ServiceID>` است
- عنوان نمایش health check در discovery canonical است (`Check.Name=<service-name>-health`)
- registration تکراری برای یک `ServiceName` وجود ندارد
- کلیدهای discovery consumer زیر `ServiceDiscovery:Services:*` از prefix سرویس در Consul قابل خواندن هستند
- وقتی سرویس در `appsettings.json` بخش `Swagger` دارد، subtree مربوط به `Swagger` در Consul موجود و قابل خواندن است
- مجموعه کلیدهای Vault با inventory کامل secretهای runtime/env سرویس هم‌خوان است (به‌جز کلیدهای provider/bootstrap transport و کلیدهای `*_BASE_URL` برای dependencyهای discovery-managed)
- هیچ resolver دستی/ad hoc برای discovery در سرویس باقی نمانده و resolve از `ResolveBaseUrlOrThrow` انجام می‌شود
- `IConfiguration` مقادیر متمرکز موردنیاز سرویس را در خود دارد
- در مسیر bootstrap/runtime هیچ silent failure باقی نمانده است
- endpoint مربوط به smoke test در محیط هدف موفق است

## Troubleshooting
- خطاهای `401/403` از Consul/Vault:
  - policy/runtime token را بررسی کنید، نه فقط وجود key را
- نبود مقدار در `IConfiguration`:
  - ترتیب `AddConfigLoaderExtension(...)` و قابلیت خواندن providerها را بررسی کنید
- سرویس بالا می‌آید ولی هنوز از local valueهای قدیمی استفاده می‌کند:
  - duplicate keyها و cleanup نهایی فایل‌های local را دوباره بررسی کنید
- mismatch در discovery:
  - نام registration در Consul، پورت و health path را بررسی کنید
  - canonical بودن `ServiceID` و مشتق بودن `CheckID=service:<ServiceID>` را بررسی کنید
  - canonical بودن `Check.Name=<service-name>-health` را بررسی کنید
  - registrationهای قدیمی/non-canonical تکراری برای همان سرویس را حذف کنید
  - وجود و صحت کلیدهای `ServiceDiscovery:Services:<Dependency>` را در Consul و تطابق آن‌ها با قرارداد نام‌گذاری target service بررسی کنید
  - resolverهای دستی را حذف و wiring مصرف‌کننده را به `ResolveBaseUrlOrThrow` منتقل کنید

## Change Log
- 2026-04-18: کنترل اجباری اضافه شد که sync باید کامل باشد: کلیدهای non-sensitive `appsettings` (از جمله `Swagger`) باید کامل در Consul باشند و مجموعه کامل secretهای runtime/env سرویس باید در Vault سینک شود، با استثنای صریح `*_BASE_URL` برای dependencyهای discovery-managed.
- 2026-04-15: کنترل اجباری اضافه شد که resolve وابستگی‌ها باید از helper shared (`ResolveBaseUrlOrThrow`) انجام شود و resolverهای دستی حذف شوند.
- 2026-04-14: کنترل اجباری برای canonical بودن `ServiceID`/`CheckID` و حذف duplicate registration در Consul اضافه شد.
- 2026-04-13: یک گام صریح برای provisioning کلیدهای discovery consumer (`ServiceDiscovery:Services:*`) در Consul app-config اضافه شد.
- 2026-04-09: گیت ترتیبی صریح اضافه شد: provisioning و validate واقعی Consul/Vault/discovery باید قبل از هر تغییر CI/CD انجام شود.
- 2026-04-09: نسخه اولیه چک‌لیست workflow مهاجرت runtime متمرکز.

## Ownership
- Owner: Platform Engineering
- Reviewers: Service owners, DevOps, Platform Engineering

## Metadata
- Last Updated: 2026-04-18
- Status: Active
- Version: 1.4.0
