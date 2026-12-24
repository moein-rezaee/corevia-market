[English](./13-sync-correctness-and-runtime-migration.md) | [فارسی](./13-sync-correctness-and-runtime-migration.fa.md)

# OpenSpec صحت سینک و مهاجرت Runtime سرویس DidarSyncService

## Metadata

- Last Updated: 2026-06-02
- Owner: DidarSyncService / Platform Engineering
- Status: In Progress - Problem 01، Problem 02، Problem 04 و Problem 05 پیاده‌سازی و به‌صورت local verify شدند؛ payload write محصول دیدار و مسیر dispatch به OrderService اصلاح شد؛ sign-off discovery/smoke سرویس deployed هنوز blocked است
- Version: 0.1.15

## Purpose

این OpenSpec کارهای اصلاحی لازم را ثبت می‌کند تا `DidarSyncService` قبل از جایگزینی امن integration رسمی دیدار-سپیدار، از نظر صحت سینک و runtime آماده شود. مبنای سند، بازبینی محلی سرویس در تاریخ 2026-05-31 و الگوی orchestration موجود در `WooSyncService` است.

## Scope

داخل دامنه:

- ایمنی cursor سفارش دیدار و کامل بودن batchها.
- رفتار snapshot/startup/schedule محصول مشابه `WooSyncService`.
- مهاجرت config و secretهای runtime به Consul/Vault و cleanup فایل‌های محلی.
- تنظیم status/stage/marker مجاز سفارش دیدار.
- اصلاح مشترک خطای resolve/create مشتری در `OrderService` برای مسیرهایی که روی WooSync و DidarSync اثر می‌گذارند.

خارج از دامنه:

- منطق محصول attribute-based در WooSync؛ سینک محصول دیدار فقط normal/simple باقی می‌ماند.
- mapping نهایی fieldهای deal دیدار که هنوز به نمونه `deal-get` دارای داده وابسته است.
- اعلام تکمیل مهاجرت بدون evidence واقعی Consul/Vault/discovery.

## Reviewed Baseline

- `WooSyncService.Infrastructure.DependencyInjection` jobهای `WooInitialProductSyncJob`، `WooOrderSyncJob`، snapshot روزانه محصول، refresh محصول در startup، و outbox hosted service را ثبت می‌کند.
- `WooInitialProductSyncJob` وقتی فعال باشد snapshot می‌سازد و projectionهای فعال را از طریق product orchestrator پردازش می‌کند.
- `WooSyncOutboxHostedService` replay محصول/سفارش را پشت marker اولیه نگه می‌دارد، وقتی order job فعال است order outbox را پردازش نمی‌کند، و retry را با lock/backoff انجام می‌دهد.
- `WooSyncService` سفارش‌ها را با `customerPhone`، `customerEmail`، نام مشتری، آدرس و آیتم‌ها به `OrderService` dispatch می‌کند.
- `OrderService.HttpCustomerResolver` در حال حاضر برای خطاهای non-success/network/timeout در lookup مشتری مقدار `null` برمی‌گرداند و سپس `GetOrCreateCustomerAsync` ممکن است مشتری جدید بسازد. بنابراین ریسک duplicate customer روی سفارش‌های WooSync و هر مسیر Didar که از `OrderService` استفاده کند اثر دارد.

## Confirmed Problems

### Problem 01 - Cursor سفارش دیدار می‌تواند از سفارش‌های پردازش‌نشده عبور کند

Severity: Critical

رفتار اولیه:

- `DidarOrderSyncOrchestrator.SyncPendingOrdersAsync` retry candidateها و همه سفارش‌های جدید دیدار را fetch می‌کند، merge می‌کند، و فقط `MaxOrdersPerRun` را پردازش می‌کند.
- `DidarOrderSource.FetchOrdersAsync(changedAfter: null, ...)` قبل از پردازش batch truncate شده، `SyncCursor` را تا بیشترین `UpdatedAt`/`CreatedAt` سفارش‌های fetch شده جلو می‌برد.

اثر:

- اگر دیدار سفارش‌های جدید بیشتری از `MaxOrdersPerRun` برگرداند، سفارش‌های بعد از limit ممکن است برای همیشه جا بیفتند چون cursor از آن‌ها عبور کرده است.

اصلاح پیاده‌شده:

- `DidarOrderSyncOrchestrator` ابتدا retry candidateها را می‌خواند و سفارش‌های جدید را فقط به اندازه ظرفیت باقی‌مانده `MaxOrdersPerRun` درخواست می‌کند.
- `IDidarOrderSource.FetchOrdersAsync` ظرفیت باقی‌مانده سفارش جدید را می‌پذیرد و قبل از پیشروی cursor، `Limit` صفحه دیدار را محدود می‌کند.
- candidateهای retry/manual که با id خوانده می‌شوند همچنان cursor-neutral هستند.

Acceptance:

- با 250 سفارش جدید و `MaxOrdersPerRun=100`، سه اجرای job همه 250 سفارش را بدون gap پردازش می‌کند.
- سفارش failed همچنان retryable می‌ماند و در صورت اجازه policy انتخاب‌شده، حرکت cursor برای سفارش‌های بعدی موفق را بی‌دلیل متوقف نمی‌کند.
- تست‌ها ثابت می‌کنند مقدار cursor برابر آخرین سفارش جدید پردازش‌شده است، نه آخرین سفارش fetch‌شده ولی drop شده.

### Problem 02 - زمان‌بندی Snapshot/Initial Sync محصول کامل نیست

Severity: High

وضعیت پیاده‌سازی: در 2026-06-01 پیاده شد؛ build، health verification در Docker، و تست‌های هدفمند initial/scheduled product sync کامل شده‌اند.

رفتار اولیه:

- گزینه‌های `DidarSync:Jobs:EnableInitialProductSyncOnStartup`، `EnableProductSnapshotSchedule`، `ProductSnapshotRunAtLocalTime` و `ProductSnapshotScheduleTimeZoneId` در option/config وجود دارند.
- فقط `DidarOrderSyncJob` از طریق `DataSyncExtension` ثبت شده است.
- snapshot محصول و product sync فقط از endpoint دستی اجرا می‌شوند و retry محصول از outbox فقط بعد از تکمیل initial sync فعال می‌شود.

اصلاح پیاده‌شده:

- job اولیه محصول دیدار مشابه الگوی WooSync اضافه شد:
  - ساخت snapshot سپیدار،
  - sync projectionهای فعال به دیدار،
  - ثبت marker اولیه در state پایدار.
- job روزانه/زمان‌بندی‌شده snapshot محصول مشابه WooSync اضافه شد و با `EnableProductSnapshotSchedule`، زمان محلی و timezone کنترل می‌شود.
- پیاده‌سازی دیدار فقط normal/simple product باقی ماند.
- replay محصول/سفارش در outbox همچنان تا وجود marker پایدار initial product sync defer می‌شود.

Acceptance:

- فعال کردن startup initial sync باعث ساخت snapshot و اجرای یک‌باره product sync می‌شود.
- فعال کردن schedule محصول باعث اجرای snapshot/product sync در زمان محلی تنظیم‌شده می‌شود.
- غیرفعال بودن هر دو تنظیم، اجرای خودکار product sync را متوقف می‌کند ولی endpointهای دستی همچنان کار می‌کنند.
- تست‌ها gateهای enabled/disabled و جلوگیری از initial sync تکراری را پوشش می‌دهند.

### Problem 03 - Sign-Off مهاجرت Config و Secretهای Runtime

Severity: Critical

وضعیت پیاده‌سازی:

- فایل واقعی `DidarSyncService.Api/.env` اکنون فقط bootstrap providerهای runtime و fallbackهای سازگاری base URL را نگه می‌دارد.
- credentialهای سرویس و secretهای API/portal دیدار در Vault provision شده‌اند و در 2026-06-01 با موفقیت خوانده شدند.
- تنظیمات runtime غیرحساس زیر prefix فعال Consul provision شده‌اند و در 2026-06-01 با موفقیت خوانده شدند.
- config مصرف‌کننده `ServiceDiscovery:Services` برای Identity به‌صورت محلی wire شده و در Consul provision شده است؛ ترافیک سپیدار مستقیم است و نباید از discovery مربوط به SepidarGateway استفاده کند.
- `IDENTITY_BASE_URL` و `SEPIDAR_BASE_URL` مطابق contract حفظ base URL به عنوان fallback سازگاری در `.env` واقعی باقی مانده‌اند؛ `SEPIDAR_BASE_URL` باید به API مستقیم سپیدار اشاره کند.
- نسخه project/service و نسخه env اصلی روی `0.1.10` همگام هستند.
- runtime مستقیم سپیدار تا provision شدن `LOGIN_USERNAME`، `LOGIN_PASSWORD` و `SEPIDAR_SERIAL` در Vault برای مسیر secret سرویس DidarSync blocked است.
- service registration/check گذرای Consul برای خود سرویس هنوز وجود ندارد، بنابراین sign-off نهایی migration runtime blocked است.

اصلاح pre-deploy تکمیل‌شده:

- همه مقدارها طبقه‌بندی شدند:
  - Consul app-config: تنظیمات عملیاتی غیرحساس مثل gateهای job، intervalها، retry limitها، retention، endpoint pathهای دیدار، نام فیلدهای search، status/stage/markerهای مجاز و default category id اگر در محیط حساس محسوب نشود.
  - Vault secrets: `DIDAR_API_KEY`، credentialهای portal اگر هنوز لازم باشند، password دیتابیس، JWT secret، service auth client secret، provider tokenها و هر مقدار credential-like.
  - فقط environment/bootstrap: `ASPNETCORE_ENVIRONMENT`، `ASPNETCORE_URLS`، `DIDARSYNC_APP_VERSION`، `CONSUL_HTTP_ADDR`، `CONSUL_HTTP_TOKEN`، `CONFIG_CENTER_PREFIX`، `VAULT_ADDR`، `VAULT_TOKEN`، `SECRET_STORE_PATH` و fallbackهای سازگاری `*_BASE_URL`.
- بعد از provisioning/read-back از Vault، secretهای runtime سرویس از `.env` واقعی حذف شدند؛ tokenهای bootstrap provider همچنان concern محیط/bootstrap هستند.
- در `appsettings.json` فقط defaultهای امن و غیرحساس local باقی مانده و overrideهای متمرکز از Consul تأمین می‌شوند.
- کلیدهای fallback `*_BASE_URL` dependencyها حفظ شدند، چون specها هنوز رفتار fallback سازگاری را تعریف می‌کنند.

Evidence لازم برای تکمیل:

- خواندن موفق کلید Consul زیر `nikplus/prd/didarsync-service` یا prefix فعال runtime: در 2026-06-01 با HTTP `200` انجام شد.
- خواندن موفق Vault با status `200` زیر secret path سرویس DidarSyncService: در 2026-06-01 با HTTP `200` انجام شد.
- startup سرویس و تأیید merge شدن مقدارها در `IConfiguration`: در انتظار verification deploy/startup.
- وضعیت Consul service discovery/check برای DidarSyncService برابر `passing`: blocked؛ query فعلی Consul هیچ check برای `didarsync-service` برنمی‌گرداند.
- موفقیت حداقل یک smoke endpoint وابسته به config/secret: در انتظار دسترسی به سرویس.

حالت Blocked:

- migration runtime تا وقتی سرویس deployed قابل دسترسی نباشد، مقدارهای merge شده از داخل سرویس verify نشوند، check مربوط به Consul discovery برابر `passing` نشود و یک smoke endpoint وابسته به config/secret موفق نشود، `Blocked/Incomplete` باقی می‌ماند.

### Problem 04 - فیلتر Status/Marker سفارش دیدار برای production امن نیست

Severity: High

وضعیت پیاده‌سازی: در 2026-06-01 برای ایمنی readiness مبتنی بر status پیاده شد؛ mapping نهایی stage/custom-marker واقعی دیدار هنوز به نمونه deal دارای داده وابسته است.

رفتار فعلی:

- `DidarApi:AllowedOrderStatuses` در default محلی خالی است، اما خالی بودن دیگر به معنی عبور همه statusها نیست.
- وقتی status مجاز وجود ندارد و `DidarApi:AllowAllOrderStatuses=false` است، source سفارش خروجی خالی برمی‌گرداند، دیدار را صدا نمی‌زند و `SyncCursor` را جلو نمی‌برد.
- `DidarApi:AllowAllOrderStatuses=true` یک حالت تست صریح غیر production است و validation تنظیمات در production آن را رد می‌کند.
- mapping قطعی production برای status/stage/custom marker دیدار هنوز با نمونه deal دارای داده اثبات نشده است.

اصلاح پیاده‌شده:

- `DidarApi:AllowAllOrderStatuses` با مقدار پیش‌فرض `false` اضافه شد.
- validation تنظیمات production اضافه شد تا وقتی `AllowedOrderStatuses` خالی باشد یا حالت allow-all فعال باشد fail-fast شود.
- filtering source سفارش اصلاح شد تا در حالت نبود readiness filter خروجی خالی بدهد و cursor را جلو نبرد.
- تست برای غیرفعال‌سازی بدون filter، fetch با allow-all صریح، و failureهای validation production اضافه شد.

اصلاح باقی‌مانده:

- اگر production به stage، pipeline، custom field یا marker نیاز دارد، readiness gate واقعی دیدار نهایی شود.
- مقدارهای مجاز غیرحساس نهایی زیر Consul app-config ذخیره شوند.

Acceptance:

- اگر order readiness filter تنظیم نشده باشد، startup production با پیام غیرحساس روشن fail-fast می‌شود.
- محیط test/local فقط با `DidarApi:AllowAllOrderStatuses=true` که در همین spec مستند شده و در production رد می‌شود، می‌تواند همه statusها را مجاز بداند.
- وقتی status مجاز وجود ندارد و allow-all غیرفعال است، fetch source خروجی خالی می‌دهد و `SyncCursor` بدون تغییر می‌ماند.

### Problem 05 - نبود مشتری باید به ساخت مشتری برسد؛ خطای پردازش باید retry شود

Severity: High

وضعیت پیاده‌سازی: در 2026-06-02 برای تفکیک failure در `OrderService` و dispatcher مستقیم Didar-to-Sepidar پیاده شد.

رفتار اولیه:

- dispatcher مستقیم سپیدار در Didar، lookup ناموفق مشتری را `null` تلقی می‌کند و ممکن است customer create کند.
- WooSync سفارش را به `OrderService` می‌فرستد؛ `OrderService.HttpCustomerResolver` هم در خطاهای non-success/network/timeout lookup مشتری مقدار `null` برمی‌گرداند و سپس `GetOrCreateCustomerAsync` ممکن است customer create کند.

اثر:

- قطعی موقت CustomerService/Sepidar lookup می‌تواند به اشتباه lookup miss عادی تفسیر شود و customer duplicate بسازد یا خطای retryable واقعی را پنهان کند.
- چون WooSync از قبل از مسیر `OrderService` استفاده می‌کند، اصلاح مشترک برای WooSync باید در `OrderService` انجام شود.

اصلاح پیاده‌شده:

- در `OrderService`، lookup miss مشتری نباید failure نهایی باشد:
  - response موفق خالی یا `404` یعنی مشتری هنوز وجود ندارد؛ بنابراین create order باید با ساخت مشتری ادامه پیدا کند.
  - در create-order flow، وقتی اطلاعات کافی برای ساخت مشتری وجود دارد، `OrderService` نباید نتیجه نهایی «مشتری یافت نشد» برگرداند.
- در `OrderService`، خطای provider/processing از lookup miss جدا شد:
  - `408`، `429`، `5xx`، timeout، خطای شبکه، خطای auth/provider، response نامعتبر provider، خطای ساخت مشتری، خطای resolve محصول/catalog یا خطای ساخت سفارش سپیدار باید درخواست create order را fail کند.
  - این خطاها باید قابل مشاهده و retryable برای caller/outbox باشند و نباید به `null`، `NotMapped` یا سفارش موفق ولی ناقص تبدیل شوند.
- `OrderService.HttpCustomerResolver` برای خطای provider در CustomerService و response نامعتبر customer-create، `CustomerResolutionException` typed throw می‌کند تا ایجاد سفارش fail شود و customer duplicate ساخته نشود.
- dispatcher مستقیم `DidarSyncService.Infrastructure.Sepidar.SepidarOrderDispatcher` اکنون `404` را lookup miss می‌داند و روی خطای non-success lookup/create exception می‌دهد؛ بنابراین orchestrator دیدار attempt سفارش را به‌صورت `Failed` و retryable ثبت می‌کند.
- DidarSync در این فاز همچنان از dispatcher مستقیم سپیدار استفاده می‌کند؛ انتقال کامل dispatch به `OrderService` گزینه معماری آینده است و برای اصلاح failure semantics blocker نیست.

Acceptance:

- ایجاد سفارش Woo با پاسخ `500` از CustomerService، customer create را صدا نمی‌زند و retry می‌شود.
- ایجاد سفارش Woo با `404` از CustomerService می‌تواند در صورت فعال بودن policy، customer create کند.
- ایجاد سفارش Woo با lookup موفق ولی خالی، customer create می‌کند و سپس سفارش را می‌سازد.
- اگر ساخت مشتری بعد از lookup miss خطا بدهد، ایجاد سفارش fail می‌شود و outbox سرویس WooSync دوباره retry می‌کند.
- ایجاد سفارش Didar همان رفتار lookup-miss-create در برابر processing-error-retry را رعایت می‌کند، چه از طریق `OrderService` و چه با contract مشابه در dispatcher خودش.

## Implementation Plan

1. قبل از تغییر کد، تست‌های cursor gap اضافه شوند.
2. مالکیت cursor و batch سفارش جدید در Didar source/orchestrator اصلاح شود.
3. jobهای initial product sync و scheduled snapshot دیدار بر اساس الگوی WooSync اضافه شوند.
4. validation امن برای readiness filter سفارش دیدار در production اضافه شود.
5. `OrderService.HttpCustomerResolver` خطای provider را جدا از not found طبقه‌بندی کند و تست مسیر WooSync `ProcessWooOrder` اضافه شود.
6. dispatch سفارش Didar با `OrderService` هم‌راستا شود یا همان طبقه‌بندی failure با تست صریح در dispatcher دیدار پیاده شود.
7. migration runtime روی endpointهای واقعی Consul/Vault/discovery اجرا شود و سپس cleanup فایل‌های محلی انجام شود.
8. `overview.md`، `contracts.md`، `acceptance.md` و changelog سرویس‌های اثرپذیر به‌روزرسانی شوند.

## Validation / Verification

- `dotnet test` برای رفتار cursor در source/orchestrator دیدار: در 2026-06-02 با ۱۷ تست در `DidarSyncService.Infrastructure.Didar.Tests` pass شد.
- `dotnet test` برای gateهای startup/schedule محصول دیدار: در 2026-06-02 با ۱۰ تست در `DidarSyncService.Infrastructure.Tests` pass شد.
- `dotnet test` برای رفتار provider-unavailable در customer resolver سرویس OrderService: در 2026-06-02 با ۲ تست در `OrderService.Infrastructure.Tests` pass شد.
- `dotnet test WooSyncService/WooSyncService.Infrastructure.Sepidar.Tests/WooSyncService.Infrastructure.Sepidar.Tests.csproj --no-restore`: در 2026-06-02 با ۱ تست pass شد و ثابت کرد وقتی verification کاتالوگ موفق است ولی `OrderService` fail می‌شود، `ProcessWooOrderAsync` نتیجه retryable `ProviderUnavailable` برمی‌گرداند.
- تست پردازش سفارش Didar که ثابت کند در transient lookup failure هیچ customer/order dispatch انجام نمی‌شود.
- `dotnet build DidarSyncService/DidarSyncService.Api/DidarSyncService.Api.csproj --no-restore`: در 2026-06-02 با یک warning قدیمی deprecation در shared Logging pass شد.
- `dotnet build OrderService/OrderService.Api/OrderService.Api.csproj --no-restore`: در 2026-06-02 با یک warning قدیمی deprecation در shared Logging pass شد.
- `scripts/docs/audit.sh`: در 2026-06-02 از نظر blocking checks pass شد؛ warningهای section موجود خارج از phase docهای DidarSyncService باقی مانده‌اند.
- evidence واقعی Consul/Vault/discovery قبل از اعلام تکمیل migration runtime.

## Troubleshooting

- اگر سفارش جدید گیر کرد، `didar.SyncCursor` و `didar.OrderSyncHistory` را از نظر آخرین timestamp پردازش‌شده دیدار با timestampهای deal fetch شده مقایسه کنید.
- اگر outbox محصول/سفارش idle بود، marker پایدار initial product sync و آخرین `ProductSyncHistory` موفق اولیه را بررسی کنید.
- اگر customer duplicate ایجاد شد، لاگ‌های `OrderService` را برای lookup failure در CustomerService درست قبل از customer create بررسی کنید.
- اگر centralized config load نشد، مطمئن شوید `AddConfigLoaderExtension(...)` همچنان قبل از options binding اجرا می‌شود و path/prefix provider را بدون log کردن secretها بررسی کنید.

## Change Log

- 2026-06-02: payload write محصول دیدار با حذف `Product.Fields` پشتیبانی‌نشده اصلاح شد، dispatch سفارش دیدار با HTTP احرازشده به `OrderService` و `BasketId` قطعی انجام شد، marker اولیه محصول در برابر batch ناقص/failed سخت‌گیرانه شد، تست‌های آداپتر دیدار با ۱۸ تست و تست‌های زیرساخت دیدار با ۱۳ تست verify شدند و DidarSyncService به `0.1.12` افزایش یافت.
- 2026-06-02: مقدار `UnitPrice` محصول دیدار قبل از save/update به عدد صحیح JSON نرمال شد، request/response خطای write دیدار در تاریخچه محصول حفظ می‌شود، gate بک‌گراند sync سفارش به جای صرفا snapshot فعال، تکمیل history سینک اولیه محصول را لازم می‌داند، تست‌های زیرساخت دیدار با ۱۹ تست و تست‌های زیرساخت سرویس دیدار با ۱۳ تست verify شدند و DidarSyncService به `0.1.14` افزایش یافت.
- 2026-06-02: lookup محصول دیدار سخت‌گیرانه شد و فقط match دقیق `Code`/`SKU`/`ProductCode` را قبل از update قبول می‌کند تا نتیجه نامرتبط search دیدار با کد محصول دیگر update نشود؛ تست‌های زیرساخت دیدار با ۲۱ تست verify شدند و DidarSyncService به `0.1.15` افزایش یافت.
- 2026-06-02: parsing منبع محصول سپیدار برای پاسخ مستقیم آرایه‌ای اصلاح شد، تست هدفمند اضافه شد، کلیدهای runtime مربوط به endpoint/job/readiness در Consul provision شد و DidarSyncService به `0.1.9` افزایش یافت.
- 2026-06-02: وابستگی SepidarGateway از مسیر runtime سپیدار در DidarSync حذف شد، مدیریت session/header مستقیم سپیدار با `SepidarExtension` اضافه شد، default مستقیم محصول به `api/Items` تغییر کرد، پوشش lookup با SKU بدون route gateway اضافه شد، تست‌های زیرساخت DidarSync با ۱۲ تست verify شدند و DidarSyncService به `0.1.10` افزایش یافت؛ runtime تا provision شدن secretهای مستقیم سپیدار blocked است.
- 2026-06-02: پوشش regression برای WooSync provider به failure semantics مشترک مشتری/provider اضافه شد: تست مستقیم `ProcessWooOrderAsync` ثابت می‌کند خطای provider در `OrderService` بعد از موفقیت verification کاتالوگ، به‌صورت retryable `ProviderUnavailable` برگردانده می‌شود.
- 2026-06-02: verification محلی فاز ۱۳ دوباره اجرا شد: تست‌های source/orchestrator دیدار با ۱۷ تست pass شدند، تست‌های job/dispatcher زیرساخت دیدار با ۱۰ تست pass شدند، تست‌های customer resolver سرویس OrderService با ۲ تست pass شدند، build API سرویس‌های DidarSyncService و OrderService pass شد و audit مستندات از نظر blocking checks pass شد. migration runtime تا زمان وجود evidence سرویس deployed برای discovery/health و smoke همچنان blocked است.
- 2026-06-02: Problem 05 با اصلاح failure semantics در `OrderService.HttpCustomerResolver` و dispatcher مستقیم سپیدار دیدار پیاده شد؛ lookup miss می‌تواند customer create کند، ولی خطای provider/create مسیر سفارش را برای retry fail می‌کند؛ نسخه‌های service/env به OrderService `1.2.14` و DidarSyncService `0.1.8` افزایش یافتند.
- 2026-06-01: Problem 04 با افزودن حالت allow-all صریح غیر production، validation fail-fast در production، و رفتار no-filter/no-cursor-advance پیاده شد؛ نسخه سرویس به 0.1.7 افزایش یافت.
- 2026-06-01: Problem 03 با wiring اکستنشن `ServiceDiscoveryExtension`، افزودن config مصرف‌کننده discovery-first برای Identity/Sepidar همراه با حفظ fallback URLها، provisioning کلیدهای غیرحساس discovery consumer در Consul، و verification خواندن Consul/Vault با HTTP `200` جلو رفت؛ migration هنوز blocked است چون DidarSyncService check گذرای Consul discovery ندارد و health endpoint runtime در دسترس نیست.
- 2026-06-01: پوشش تست Problem 02 برای gateهای startup initial sync، skip بر اساس marker پایدار initial، gate غیرفعال بودن Sepidar، اعتبارسنجی schedule نامعتبر، و اجرای runner زمان‌بندی‌شده روزانه کامل شد.
- 2026-06-01: Problem 02 با `DidarInitialProductSyncJob`، `DidarProductSnapshotDailyHostedService` و `IProductSnapshotSyncRunner` پیاده شد؛ نسخه سرویس به 0.1.4 افزایش یافت.
- 2026-06-01: Problem 01 با محدود کردن fetch سفارش جدید دیدار به ظرفیت باقی‌مانده batch قبل از جلو بردن cursor پیاده شد؛ پوشش unit اضافه شد و نسخه سرویس به 0.1.3 افزایش یافت.
- 2026-05-31: OpenSpec اصلاحی برای صحت sync، هم‌راستایی با WooSync، مهاجرت runtime و failure handling مشترک مشتری ایجاد شد.

## Ownership

- Owner: DidarSyncService / Platform Engineering.
- مالک cross-service برای Problem 05: OrderService، چون مسیر ایجاد سفارش WooSync از OrderService عبور می‌کند.
