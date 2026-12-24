# قراردادهای مهاجرت Runtime برای CustomerService

[English](./contracts.md) | [فارسی](./contracts.fa.md)

## Idempotency مشتری حقیقی

- endpoint `POST /v1/api/RealCustomer` فیلد `phoneNumber` را می‌پذیرد و آن را در جریان ثبت مشتری سپیدار ذخیره می‌کند.
- پیش از تخصیص هر شناسه سپیدار، CustomerService مشتری حقیقی موجود را با کد ملی، تلفن، ایمیل و نام/نام خانوادگی دقیق بررسی می‌کند.
- در صورت match، شناسه مشتری موجود برگردانده می‌شود و رکورد تکراری در `ACC.DL` یا `GNR.Party` ایجاد نمی‌شود.
- اگر عنوان متناظر در `ACC.DL` وجود داشته باشد اما party متناظر پیدا نشود، همان `DLId` استفاده می‌شود و رکورد تفصیلی تکراری درج نمی‌شود.
- شناسه‌های جدید همچنان فقط توسط `FMK.spGetNextId` سپیدار تخصیص داده می‌شوند.

## Local Audit Contract

- `appsettings.json` بررسی شده: بله (`CustomerService.Api/appsettings.json`)
- `.env` واقعی بررسی شده: بله (`CustomerService.Api/.env`)
- `docker-compose.yml` بررسی شده: بله (`CustomerService/docker-compose.yml`)
- `Program.cs` بررسی شده: بله (`CustomerService.Api/Program.cs`)
- option classها بررسی شده: بله (`SepidarOptions`، `SepidarDbOptions`، `RestClientOptions` و optionsهای provider policy)
- keyهای بلااستفاده/duplicate محلی حذف شده: بله (`.env` به bootstrap-only پاکسازی شد)

## Classification Contract

- keyهای config تحت مدیریت Consul:
  - `service-provider/*`
  - `jwt/*`
  - `swagger/*`
  - `sepidar/*`
  - `http-client-rest/*`
  - `data-sync/jobs/*`
- keyهای secret تحت مدیریت Vault:
  - `JWT_SECRET`، `SERVICE_AUTH_CLIENT_SECRET`
  - `SQLSERVER_*`
  - `REDIS_*`
  - `CACHE_ENCRYPTION_KEY`
- قرارداد resolve endpoint سپیدار:
  - منبع اصلی: کلیدهای متمرکز `ServiceDiscovery:Services:Sepidar:ServiceName` / `ServiceDiscovery:Services:Sepidar:ServiceNames`
  - فرمت استاندارد نام discovery: `nikplus-prd-online-shop-node-port`
  - منبع fallback: `SEPIDAR_BASE_URL` / `Sepidar:BaseUrl` از `IConfiguration` (env لودشده)
- قرارداد resolve endpoint سرویس Identity:
  - منبع اصلی: کلیدهای متمرکز `ServiceDiscovery:Services:Identity:ServiceName` / `ServiceDiscovery:Services:Identity:ServiceNames`
  - فرمت استاندارد نام discovery: `nikplus-prd-online-shop-node-port`
  - منبع fallback: `IDENTITY_BASE_URL` / `ServiceAuth:IdentityBaseUrl` از `IConfiguration` (env لودشده)
- آیتم‌های discovery تحت مدیریت Consul:
  - نام رجیستری سرویس: `customer-service`
  - شناسه رجیستری سرویس: `nikplus-prd-online-shop-customer-service-5265`
  - شناسه چک سرویس: `service:nikplus-prd-online-shop-customer-service-5265`
  - health check path برابر `/health`
- keyهای local که فقط برای bootstrap نگه داشته می‌شوند:
  - `ASPNETCORE_ENVIRONMENT`
  - `ASPNETCORE_URLS`
  - `CONSUL_HTTP_ADDR`
  - `CONSUL_HTTP_TOKEN`
  - `CONFIG_CENTER_PREFIX`
  - `VAULT_ADDR`
  - `VAULT_TOKEN`
  - `SECRET_STORE_PATH`
  - `CUSTOMER_APP_VERSION`

## قرارداد خواندن پروفایل احرازشده
- `GET /v1/api/Me/Customer` به‌صورت پیش‌فرض `fresh=true` است (متفاوت از پیش‌فرض `fresh=false` قرارداد `ByPhone` پایین‌تر): این خواندن پروفایل خود کاربره، نه یه مسیر همزمان حساس مثل checkout سبد خرید، پس می‌تونه به‌صورت پیش‌فرض یه تلاش hydration زنده‌ی محدودشده برای مانده‌حساب رو تحمل کنه.
- `GET /v1/api/Me/Customer?fresh=false` می‌تونه صراحتاً پاس داده بشه تا مسیر فقط-cache رو اجباری کنه، وقتی caller نیازی به مانده‌حساب زنده نداره.
- مسیر `fresh=true` اینجا از همون قاعده‌ی hydration محدودشده که برای `fresh=true` قرارداد `ByPhone` پایین‌تر هست پیروی می‌کنه (به Data Contract Rule نگاه کنید): هیچ‌وقت نباید یه بازخوانی کامل لیست مشتریان سپیدار رو trigger کنه، فقط یه hydration هدفمند و با بودجه‌ی زمانی برای یک مشتری.

## Naming Contract

- Consul prefix: `nikplus/online-shop/prd/customer-service`
- نمونه keyهای نسبی Consul:
  - `jwt/issuer`
  - `jwt/audience`
  - `service-provider/default-provider`
  - `sepidar/cache-ttl/customers-minutes`
  - `http-client-rest/timeout-seconds`
- Vault secret path: `nikplus/online-shop/prd/customer-service`
- نمونه keyهای Vault:
  - `JWT_SECRET`
  - `SERVICE_AUTH_CLIENT_SECRET`
  - `SQLSERVER_PASSWORD`
  - `REDIS_PASSWORD`
- نام سرویس discovery / health path:
  - `customer-service` / `/health`
  - discovery یک concern عملیاتی در Consul agent/catalog است و به‌صورت app-config زیر prefix سرویس نگه‌داری نمی‌شود.

## Execution Order Contract

- cleanup محلی قبل از provisioning متمرکز کامل شده است: بله.
- Consul config، Vault secrets و discovery registration قبل از تغییر CI/CD ایجاد/به‌روزرسانی می‌شوند: گیت عملیاتی الزامی.
- قبل از هر تغییر CI/CD، خوانایی providerها و سلامت discovery verify می‌شود: گیت عملیاتی الزامی.
- تا زمان موفقیت provisioning و verify خوانایی/سلامت، تغییرات CI/CD بلوکه هستند: بله.
- CI variableهای bootstrap با کلیدهای عمومی مشترک (`CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`) و بدون نسخه per-service استفاده می‌شوند: بله.
- prefix/path مخصوص سرویس در deploy job از base path مشترک + suffix سرویس مشتق می‌شود: بله (`.../customer-service`).

## Bootstrap Order Contract

- sourceهای پایه config قبل از `AddConfigLoaderExtension(...)` اضافه می‌شوند: بله.
- `AddConfigLoaderExtension(...)` قبل از options binding اجرا می‌شود: بله.
- `AddConfigLoaderExtension(...)` قبل از registrationهای وابسته به config اجرا می‌شود: بله.
- سرویس‌ها/extensionهای وابسته به مقادیر متمرکز:
  - `JwtSecurityExtension`
  - `HttpClientRestExtension`
  - `CacheExtension`
  - `ServiceAuthExtension` در wiring پروایدر SepidarRest
  - provider-selection/options در `AddCustomerInfrastructure`

## Authorization Scope Contract

- policyهای احراز هویت فقط scopeهای نقطه‌ای را می‌پذیرند.
- claimهای `scope` می‌توانند به‌صورت یک claim با مقادیر space-separated یا چند claim جداگانه باشند.
- scopeهای پشتیبانی‌شده:
  - read: `customer.read`
  - write: `customer.write`
  - self: `customer.self`
- `POST /v1/api/RealCustomer` باید با policy `CustomerWriteAccess` قابل دسترسی باشد (SuperAdmin یا توکن سرویس با scope `customer.write`).

## Failure Handling Contract

- رفتار نبود config الزامی: fallback به local با warning قابل مشاهده از `ConfigLoaderService`.
- رفتار نبود secret الزامی: fallback به local با warning قابل مشاهده از `ConfigLoaderService`.
- رفتار خطاهای `401/403`: ثبت warning برای provider access failure + fallback؛ در عملیات migration به‌عنوان شکست گیت اعتبارسنجی.
- رفتار path/mount/prefix نامعتبر: warning با ذکر prefix/path + fallback؛ قبل از sign-off باید اصلاح شود.
- رفتار failure در discovery registration: گیت اعتبارسنجی runtime/deploy مردود می‌شود.
- مسیرهای shared logging/error handling مورد استفاده:
  - `builder.AddLoggingExtension()` + `app.UseLoggingExtension()`
  - `builder.Services.AddErrorHandling()` + `app.UseErrorHandling()`

## Data Contract Rule

- قراردادهای بیرونی نباید شناسه‌های داخلی/Provider را افشا کنند.
- schemaهای Swagger باید با payload واقعی HTTP منطبق باشند.
- جستجوی مشتری با شماره تلفن باید ارقام ASCII، فارسی و عربی-هندی را پیش از مقایسه به فرم ASCII canonical نرمال‌سازی کند.
- پاسخ cache تقسیمات کشوری باید شناسه کشور، استان، شهر و referenceهای والد را با business id سرویس CustomerService برگرداند. اگر Sepidar هنگام خواندن یا refresh cache شناسه عددی خام بدهد، سرویس قبل از برگرداندن داده آدرس به مصرف‌کننده‌های پروفایل یا سبد خرید آن را normalize می‌کند.
- `GET /v1/api/Customer/ByPhone/{phoneNumber}` به‌صورت پیش‌فرض با `fresh=false` یک قرارداد lookup مبتنی بر cache برای مصرف‌کننده‌های synchronous مثل checkout سبد خرید است. مسیر پیش‌فرض نباید برای hydrate کامل مشتری، `GET /v1/api/Customers/{CustomerID}` را روی SepidarGateway صدا بزند.
- `GET /v1/api/Customer/ByPhone/{phoneNumber}?fresh=true` (`forceRefresh` توی `SepidarCustomerRepository`) می‌تونه یه hydration **هدفمند و با بودجه‌ی زمانی** برای همون مشتری خاص درخواست‌شده انجام بده (`TryHydrateWithBudgetAsync`، بودجه‌ی ثابت، فعلاً ۴ ثانیه)، وقتی caller صراحتاً به مانده‌حساب تازه‌تر نیاز داره.
- `fresh=true` هیچ‌وقت نباید به‌عنوان بخشی از یه lookup تک‌مشتری، یه بازخوانی کامل لیست مشتریان سپیدار (`SepidarDataCache.RefreshCustomersAsync()`) رو trigger کنه. اون فراخوانی کل لیست مشتریان سپیدار رو بدون هیچ محدودیت زمانی خودش دوباره می‌کشه و روی یه tenant بزرگ می‌تونه دقیقه‌ها طول بکشه — این دقیقاً همون رگرسیونی بود که deploy شد و روی production زنده رفع شد؛ به `CustomerService/docs/specs/changelog.md` ورودی `1.0.23` نگاه کنید. لیست مشتریان فقط طبق TTL خودش از طریق snapshot cache تازه میشه، هیچ‌وقت به‌صورت حریصانه داخل یه lookup تک‌مشتری.
- اگر lookup مبتنی بر cache مشتری رو پیدا کنه ولی تلاش hydration محدودشده کند، ناموفق، یا فراتر از بودجه‌ش باشه، پاسخ باید مشتری cache‌شده رو برگردونه و بیشتر بلاک نشه — هم برای caller های `fresh=false` هم `fresh=true`.

## Verification Contract

- دسترسی providerها با runtime token/credential واقعی verify شده: بله.
- keyهای inject شده در `IConfiguration` verify شده: مسیر bootstrap در `Program.cs` تضمین می‌کند.
- discovery registration در Consul verify شده: بله.
- شناسه‌های عملیاتی `ServiceID/CheckID` در Consul اعتبارسنجی شد: بله.
- endpointهای smoke test: `/` و `/health` + حداقل یک endpoint کسب‌وکاری وابسته به config/secret.

<!-- CHANGE_GOVERNANCE_SPEC_2026_02_17 -->

## Change Governance Requirements

- 2026-04-11: یکپارچه‌سازی فرمت scope به حالت نقطه‌ای (`customer.read`/`customer.write`/`customer.self`) و حذف فرم دونقطه‌ای.

- برای هر تغییر، ارزیابی version bump الزامی است.
- اگر رفتار runtime/deployment تغییر کند، در صورت نیاز main environment version key و project version metadata باید به‌روزرسانی شوند.
- وقتی قرارداد/رفتار/validation/error handling تغییر می‌کند، spec و implementation باید هم‌زمان به‌روزرسانی شوند.
- کیفیت implementation باید این موارد را حفظ کند:
  - Clean Code
  - Clean Architecture boundaries
  - CQRS + Vertical Slice compatibility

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
