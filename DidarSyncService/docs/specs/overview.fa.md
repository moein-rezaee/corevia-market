[English](./overview.md) | [فارسی](./overview.fa.md)

# DidarSyncService Overview Spec

> ⚠️ **منسوخ‌شده (DEPRECATED)** — DidarSyncService با provider دیدار توی ریپوی `corevia-sync` جایگزین شده. هیچ فیچر جدیدی اینجا اضافه نکنید. این سرویس در یک پاک‌سازی بعدی، بعد از اینکه corevia-sync کاملاً جایگزینش شد، از corevia-market حذف خواهد شد. برای پیاده‌سازی فعال به corevia-sync مراجعه کنید.

## Scope

- سرویس: `DidarSyncService`
- جهت محصول: `CatalogService(Sepidar-backed) -> Didar`
- جهت سفارش: `Didar -> Sepidar`
- مدل محصول: فقط `Normal`
- نقش integration: پیاده‌سازی کامل و مستقل معادل سینک سپیدار/دیدار؛ مکمل integration رسمی دیدار نیست.
- منطق خارج از scope: attribute-based sync، parent/variation، گروه‌بندی SKU برای attribute، ساخت term/attribute در مقصد.

## Service Responsibilities

- ارکستریشن سینک محصولات از مسیر `CatalogService` به دیدار.
- ارکستریشن سینک سفارشات دیدار به سپیدار.
- ساخت و نگه‌داری snapshot/projection از دیتاست محصولات `CatalogService` قبل از upsert به دیدار.
- اجرای سینک اولیه، زمان‌بندی‌شده و event/outbox-driven برای محصولات.
- اجرای سینک پیوسته سفارشات دیدار و retry سفارش‌های ناموفق/ناتمام.
- نگه‌داری تاریخچه نهایی هر تلاش سینک محصول و سفارش.
- نگه‌داری outbox برای retry خطاهای موقت و defer کردن کارهایی که قبل از آماده بودن وابستگی‌ها دریافت می‌شوند.
- محافظت endpointهای عملیاتی با JWT و policy اختصاصی سرویس.
- نگه‌داری آداپترهای `CatalogService`/provider سپیدار و Didar در Infrastructure و جلوگیری از نشت DTO بیرونی به Domain/Application.

## Integration Ownership

- `DidarSyncService` مالک کامل اجرای سینک بین سپیدار و دیدار است.
- integration رسمی دیدار-سپیدار نباید همزمان برای همان tenant/company همان write pathها را اجرا کند.
- محصول فقط از `CatalogService` به دیدار upsert می‌شود و DidarSyncService نباید API سپیدار را مستقیم صدا بزند.
- سفارش/معامله فقط از دیدار خوانده می‌شود. ایجاد مستقیم سفارش/فاکتور سپیدار توسط DidarSyncService غیرفعال است؛ DidarSyncService سفارش را به `OrderService` می‌فرستد و write سپیدار مالکیت `OrderService` است.
- جلوگیری از duplicate سفارش در سپیدار وظیفه همین سرویس است و با history موفق، unique constraint و idempotency payload انجام می‌شود.
- اگر از پنل دیدار قابلیت اتصال سپیدار فعال شده باشد، باید برای مسیرهای write متناظر با این سرویس غیرفعال یا از نظر دامنه داده جدا شود.

## Architecture Shape

- `DidarSyncService.Domain`: entityها، enumها و portهای مستقل از Sepidar/Didar.
- `DidarSyncService.Application`: command/query، validation، orchestration قراردادمحور، options.
- `DidarSyncService.Infrastructure`: DbContext، repositoryها، outbox، hosted jobs، runtime startup guard.
- `DidarSyncService.Infrastructure.Sepidar`: آداپتر provider سپیدار که محصول را فقط از `CatalogService` می‌خواند و به مدل core نگاشت می‌کند.
- `DidarSyncService.Infrastructure.Didar`: client/source/dispatcher دیدار و mapping به مدل core.
- `DidarSyncService.Api`: composition root، controllers، auth، swagger، health.

## Product Sync Flow

1. source محصول همه محصولات واجدشرایط را صفحه‌به‌صفحه از `CatalogService` دریافت می‌کند.
2. source provider DTOهای `CatalogService` را به `DidarProductSyncInput` نگاشت می‌کند.
3. snapshot builder رکورد `ProductSnapshot` با وضعیت `Building` می‌سازد.
4. projectionهای فعال محصول در `ProductProjection` ذخیره می‌شوند.
5. snapshot جدید `Completed` و active می‌شود؛ snapshot قبلی archive و projectionهای قبلی soft-delete می‌شوند.
6. product sync job از projection فعال می‌خواند.
7. orchestrator محصول با lookup مقصد بر اساس SKU/code تصمیم create/update می‌گیرد.
8. آداپتر Didar محصول را در دیدار create/update می‌کند.
9. تاریخچه محصول با وضعیت نهایی `Created`، `Updated`، `Skipped` یا `Failed` ثبت می‌شود.

## Product Eligibility

- محصول باید فعال باشد.
- محصول باید کد/SKU پایدار داشته باشد.
- موجودی باید مثبت باشد، مگر اینکه تنظیم runtime اجازه ثبت محصول ناموجود در دیدار را بدهد.
- قیمت فروش باید معتبر و بزرگ‌تر از صفر باشد، مگر اینکه دیدار برای محصول فقط catalog metadata بخواهد و قیمت در contract فاز integration حذف شود.
- وزن، واحد، گروه کالا و تصویر اختیاری هستند و نبودشان نباید باعث شکست شود مگر در فاز mapping به‌عنوان required قطعی شوند.

## Phase 03 Snapshot Behavior

- مسیر دستی ساخت snapshot با `POST /v1/api/products/sync/snapshot` فعال است.
- full-fetch محصول از `CatalogSync:ProductEndpoint` روی `CatalogService` استفاده می‌کند؛ lookup تک‌محصول از `CatalogSync:ProductByCodeEndpointTemplate` استفاده می‌کند.
- mapping سپیدار raw payload و hash نسخه را در projection نگه می‌دارد تا فازهای بعدی بتوانند تغییر داده منبع را تشخیص دهند.
- duplicate code در source سپیدار خطای validation است و snapshot را `Failed` می‌کند.
- `DidarInitialProductSyncJob` با `DataSyncExtension` ثبت شده است؛ وقتی `DidarSync:Jobs:EnableInitialProductSyncOnStartup=true` باشد snapshot مبتنی بر `CatalogService` را می‌سازد، projectionهای فعال را به دیدار sync می‌کند، و فقط بعد از marker کامل initial sync بدون failed/in-flight در `ProductSyncHistory` اجرای startup بعدی را skip می‌کند.
- `DidarProductSnapshotDailyHostedService` وقتی `DidarSync:Jobs:EnableProductSnapshotSchedule=true` باشد همین جریان snapshot/full-sync را روزی یک‌بار در زمان محلی تنظیم‌شده اجرا می‌کند.

## Order Sync Flow

1. Didar order source سفارش‌های جدید بعد از cursor موفق قبلی را دریافت می‌کند.
2. order sync job سفارش‌های جدید را با retry candidates ترکیب می‌کند.
3. هر سفارش به `DidarOrderSyncInput` نگاشت می‌شود.
4. dispatcher سفارش نباید API سپیدار را مستقیم صدا بزند.
5. dispatcher سفارش با HTTP داخلی احرازشده به endpoint create سرویس `OrderService` می‌فرستد و `BasketId` قطعی را از `DidarOrderId` می‌سازد.
6. تاریخچه سفارش با provider ids و payload/error نهایی ثبت می‌شود.
7. سفارش‌هایی با وضعیت نهایی موفق دوباره پردازش نمی‌شوند.

## Phase 07 Continuous Order Sync Behavior

- `DidarOrderSyncJob` با `DataSyncExtension` ثبت می‌شود و فقط وقتی `DidarSync:Jobs:EnableOrderSyncJob=true` باشد اجرا می‌شود.
- فاصله اجرای پیش‌فرض job از `DidarSync:Jobs:OrderSyncIntervalSeconds` خوانده می‌شود و در `DataSync:Jobs:DidarOrderSync` قابل override است.
- قبل از پردازش سفارش، اگر `DidarSync:OrderSync:RequireActiveProductSnapshot=true` باشد باید snapshot فعال و کامل‌شده محصول برای provider محصول وجود داشته باشد.
- هر cycle سفارش‌های retryable از `OrderSyncHistory` را می‌خواند، سپس سفارش‌های جدید را فقط تا ظرفیت باقی‌مانده `DidarSync:OrderSync:MaxOrdersPerRun` از `IDidarOrderSource` دریافت می‌کند، duplicateهای batch را با `DidarOrderId` حذف می‌کند و batch را پردازش می‌کند.
- فاز اصلاحی ۱۳ رفتار cursor را اصلاح کرد: source دیدار page size را به ظرفیت باقی‌مانده سفارش جدید محدود می‌کند و orchestrator فقط بعد از رسیدن سفارش به `Success` یا `Skipped` cursor را جلو می‌برد، بنابراین سفارش fetch شده ولی failed همچنان retryable می‌ماند و با checkpoint پایدار جا نمی‌افتد.
- orchestrator برای سفارش موفق دوباره dispatcher سپیدار را صدا نمی‌زند و نتیجه را با `Skipped` در history ثبت می‌کند.
- خطاهای mapping مثل SKU ناموجود یا customer غیرقابل resolve با `NotMapped` ثبت می‌شوند.
- خطاهای موقت یا exceptionهای غیرنگاشتی با `Failed` ثبت می‌شوند و تا سقف `DidarSync:OrderSync:RetryCount` retry می‌شوند.
- endpointهای دستی `POST /v1/api/orders/sync/run` و `POST /v1/api/orders/sync/{didarOrderId}` از همان orchestrator استفاده می‌کنند.

## Phase 08 Outbox Behavior

- `DidarSyncOutboxHostedService` حلقه مستقل outbox است و با `DidarSync:Outbox:Enabled` فعال/غیرفعال می‌شود.
- outbox منبع truth اولیه نیست؛ itemها از آخرین historyهای failed/retryable محصول و سفارش seed می‌شوند.
- product outbox با type `ProductSyncByCode` از projection فعال همان code استفاده می‌کند و بعد از sync موفق/skip شده `Succeeded` می‌شود.
- order outbox با type `OrderSyncByDidarOrderId` سفارش را از دیدار با id می‌خواند و از همان orchestrator سفارش استفاده می‌کند.
- اگر job پیوسته سفارش فعال باشد، order outbox اجرا نمی‌شود تا retry سفارش فقط از یک مسیر انجام شود.
- product/order outbox تا قبل از تکمیل initial product sync marker مبتنی بر history defer می‌شود تا eventهای زودهنگام از بین نروند.
- marker اولیه state پایدار دیتابیس است و فقط وقتی معتبر است که آخرین batch اولیه row نهایی `Created`، `Updated` یا `Skipped` داشته باشد و هیچ row failed یا in-flight نداشته باشد.
- failure outbox با lock release، backoff نمایی و jitter برای تلاش بعدی ذخیره می‌شود.
- endpointهای عملیاتی outbox برای مشاهده و retry دستی عبارتند از `GET /v1/api/outbox` و `POST /v1/api/outbox/{id}/retry`.
- webhook/event inbound endpoint فقط بعد از قطعی شدن contract رسمی provider اضافه می‌شود؛ فاز ۸ endpoint حدسی اضافه نمی‌کند.

## Phase 09 Runtime Hardening Behavior

- `DidarSyncStartupDependencyInitializer` قبل از باز شدن pipeline وب، دیتابیس را initialize می‌کند.
- خطاهای موقت اتصال دیتابیس با delay تنظیم‌پذیر `DidarSync:Startup:RetryDelaySeconds` retry می‌شوند؛ خطای غیرقابل بازیابی startup را متوقف می‌کند.
- JWT با `JwtSecurityExtension` فعال است و secret از `JWT_SECRET` یا تنظیم متناظر Jwt خوانده می‌شود.
- عملیات تغییر state محصول، سفارش و retry outbox به policy `DidarSyncWrite` نیاز دارند؛ مشاهده outbox با `DidarSyncRead` یا `DidarSyncWrite` مجاز است.
- HttpClient داخلی `OrderService` با `ServiceAuthExtension.AddServiceAuth` توکن M2M تزریق می‌کند؛ دیدار از auth اختصاصی query string `DidarApi:ApiKeyQueryName=apikey` استفاده می‌کند.
- `ServiceDiscoveryExtension` در composition root ثبت شده است؛ فراخوانی‌های Identity و OrderService ابتدا از config مصرف‌کننده `ServiceDiscovery:Services` resolve می‌شوند و URLهای legacy فقط fallback سازگاری هستند.
- EventBus و ServiceAuth event bridge در composition root ثبت شده‌اند، اما مصرف event تا قطعی شدن contract inbound provider غیرفعال می‌ماند.
- `DidarSyncRetentionCleanupHostedService` طبق `DidarSync:Cleanup` داده‌های قدیمی product/order/webhook history و outbox موفق را پاک می‌کند.
- cleanup سفارش‌های موفق را نگه می‌دارد تا idempotency سفارش دیدار به سپیدار حفظ شود.

## Didar API Alignment Behavior

- همه requestهای دیدار با `apikey` در query string ارسال می‌شوند و header فرضی Bearer برای دیدار استفاده نمی‌شود.
- gateway محصول lookup را با `DidarApi:ProductSearchEndpoint` و payload `From`/`Limit`/`Criteria` انجام می‌دهد؛ create/update از endpoint save تنظیم‌پذیر با wrapper رسمی `Product` و `ProductCategoryId` پیش‌فرض استفاده می‌کند.
- gateway محصول metadata محلی را به شکل `Product.Fields` به دیدار ارسال نمی‌کند، چون product-save دیدار روی شکل‌های metadata پشتیبانی‌نشده HTTP `400` می‌دهد.
- source دیدار از `api/deal/search_v2` فقط به عنوان carrier معامله استفاده می‌کند و سپس `AccountingInvoice/GetListByDealId` و `AccountingInvoice/Get` را می‌خواند تا فقط سند فاکتور تاییدشده دیدار، نه معامله خام، به سفارش سپیدار تبدیل شود.
- parser دیدار envelope رسمی `Response`، `Response.List` و `Response.TotalCount` را می‌خواند و fallbackهای قبلی فقط برای سازگاری باقی مانده‌اند.
- اگر caller زمان `changedAfter` ندهد، مقدار cursor از `SyncCursor` با نام `DidarApi:OrderCursorName` خوانده می‌شود.
- ایمنی cursor فاز اصلاحی ۱۳ با محدود کردن fetch سفارش جدید به ظرفیت قابل پردازش باقی‌مانده و پیشروی cursor فقط بعد از پردازش موفق یا skipped پیاده شده است؛ readهای retry با id همچنان cursor-neutral می‌مانند.
- statusهای خارج از `DidarApi:ApprovedInvoiceStatuses` قبل از خروجی core حذف می‌شوند؛ فیلتر فاکتور تاییدشده خالی خروجی سفارش نمی‌دهد مگر اینکه `DidarApi:AllowAllOrderStatuses=true` باشد، و این حالت در production رد می‌شود.
- مسیر fetch با id از `DidarApi:InvoiceGetEndpoint` استفاده می‌کند و cursor را تغییر نمی‌دهد.

## آمادگی فاز اصلاحی ۱۳

- فاز ۱۳ برای mapping نهایی readiness واقعی دیدار و sign-off نهایی migration runtime باز است. ایمنی cursor، هم‌سطحی jobهای محصول startup/schedule، validation امن status readiness در production و failure semantics lookup مشتری پیاده شده‌اند.
- کار پیاده‌سازی Problem 03 برای خواندن محصول از مسیر `CatalogService` اصلاح شد: کلیدهای discovery مصرف‌کننده Identity/Order باقی مانده‌اند، `ServiceDiscoveryExtension` ثبت شده، `IDENTITY_BASE_URL` و `ORDER_BASE_URL` حفظ شده‌اند و نسخه سرویس/env برابر `0.1.23` است. ترافیک مستقیم محصول/سفارش سپیدار در DidarSyncService ممنوع است. read-back واقعی Consul وجود `CatalogSync:*` و `ProductSourceProvider=CatalogService` را تایید کرد و read-back واقعی Vault نبود کلیدهای مستقیم سپیدار/portal اتصال Didar-Sepidar را تایید کرد.
- jobهای initial product sync در startup و scheduled product snapshot اکنون snapshot سپیدار را می‌سازند، projectionهای فعال را به دیدار sync می‌کنند و از marker پایدار initial sync استفاده می‌کنند که با batch اولیه ناقص/failed معتبر نمی‌شود.
- dispatch سفارش production نباید با readiness filter خالی اجرا شود، مگر اینکه spec سرویس برای محیط غیرproduction کنترل‌شده صریحا اجازه همه statusها را داده باشد.
- مهاجرت runtime ناقص است مگر اینکه خواندن موفق Consul زیر prefix فعال DidarSync، خواندن Vault با status `200`، verification مقدارهای merge شده در `IConfiguration`، check passing در Consul discovery و یک smoke endpoint وابسته به config/secret ثبت شود.
- lookup miss مشتری باید از خطای provider جدا باشد: lookup خالی/`404` قطعی می‌تواند طبق policy مشتری بسازد، ولی `408`، `429`، `5xx`، timeout، خطای شبکه، auth/provider، response نامعتبر، خطای ساخت مشتری، خطای resolve محصول/catalog یا خطای ساخت سفارش سپیدار باید fail و retryable بماند.

## Remaining Verification Work

- فازهای ۰۱ تا ۰۹ پیاده‌سازی شده‌اند، اما تست خودکار اختصاصی برای چند رفتار persistence/dispatcher/job/outbox هنوز بدهی پروژه است؛ تست‌های آداپتر دیدار در `DidarSyncService.Infrastructure.Didar.Tests` با ۱۱ سناریو pass شده‌اند.
- فاز ۱۰ end-to-end هنوز انجام نشده و وابسته به اجرای smoke/live با محیط واقعی دیدار و سپیدار است.
- Correction Phase 11 شکل فنی API دیدار را اصلاح کرده است؛ live read-only فاز ۱۲ تایید کرد که `product-search` می‌تواند `Response` آرایه‌ای برگرداند و `deal-search` شیء `Response` با `TotalCount` و `List` می‌دهد. rollout سینک سفارش اکنون علاوه بر آن به sample فاکتور تاییدشده از endpoint فاکتور نیاز دارد.
- Correction Phase 12 برای smokeهای read-only محصول/معامله و write کنترل‌شده محصول با API key واقعی اجرا و خروجی sanitize شده ثبت شده است؛ `deal-get` به نبود `DIDAR_SMOKE_DEAL_ID` موکول است.
- نمونه deal دارای line/customer/address، status/marker واقعی و verification سپیدار هنوز برای Done شدن فاز ۱۰ باقی است.

## Runtime Rules

- startup باید اتصال دیتابیس را hard dependency بداند و تا آماده شدن آن retry کند.
- اتصال broker/event bus باید با retry مدیریت شود و خطای موقت باعث terminate فرایند نشود.
- job سفارش تا وجود snapshot فعال و کامل‌شده محصول اجرا نمی‌شود، مگر `DidarSync:OrderSync:RequireActiveProductSnapshot=false` باشد.
- dispatch سفارش از تنظیمات `DidarSync:OrderDispatch` و fallback سازگاری `ORDER_BASE_URL` برای فراخوانی احرازشده `OrderService` استفاده می‌کند.
- احراز هویت سرویس DidarSync مقدار `catalog.read order.write` را درخواست می‌کند؛ کلاینت Identity با شناسه `didarsync-service` باید هر دو scope را داشته باشد تا خواندن `CatalogService` و write در `OrderService` مجاز باشد.
- خطاهای اتصال، timeout و throttling در Sepidar/Didar retryable هستند.
- خطاهای validation داده با وضعیت `Skipped` یا `NotMapped` ذخیره می‌شوند و تا تغییر داده منبع retry بی‌نهایت نمی‌شوند.
- endpointهای عملیاتی باید با JWT و policyهای read/write اختصاصی سرویس محافظت شوند.
- cleanup retention نباید رکوردهای موفق سفارش را حذف کند، چون unique success history بخشی از idempotency سفارش است.

## Configuration Groups

- `DidarSync`: تنظیمات عمومی سرویس، jobs، startup، outbox و provider selection.
- `DidarSyncDb`: provider دیتابیس، connection و timeout.
- `CatalogSync`: تنظیمات source محصول از مسیر `CatalogService`.
- `DidarApi`: base url، auth، timeout، paging، rate limit و mapping دیدار.
- `ServiceAuth`: ارتباطات داخلی سرویس‌ها.
- `EventBus`: مصرف eventها و publish رویدادهای داخلی در صورت نیاز.
- bootstrap providerهای runtime متمرکز از `CONSUL_HTTP_ADDR`، `CONSUL_HTTP_TOKEN`، `CONFIG_CENTER_PREFIX`، `VAULT_ADDR`، `VAULT_TOKEN` و `SECRET_STORE_PATH` استفاده می‌کند؛ کلیدهای fallback وابستگی با الگوی `*_BASE_URL` باقی می‌مانند مگر اینکه spec سرویس صریحا حذف آن‌ها را مجاز کند.
- تاریخچه‌های عملیاتی به‌صورت پیش‌فرض ۲۴ ساعت نگه‌داری و روزانه در تراکنش‌های محدود پاک می‌شوند؛ فقط آخرین success هر سفارش برای idempotency محفوظ می‌ماند.
- فقط دیتابیس اختصاصی DidarSync در SQL Server روی recovery model نوع `SIMPLE` قرار می‌گیرد و دیتابیس سپیدار/مشتری تغییر نمی‌کند.

## Last Updated

- 2026-06-02
