[English](./acceptance.md) | [فارسی](./acceptance.fa.md)

# DidarSyncService Acceptance Spec

## Current Implementation Status - 2026-06-02

- فازهای ۰۱ تا ۰۹ در کد پیاده‌سازی شده‌اند و معیارهای پذیرش این فایل برای همان فازها معیار رفتار مورد انتظار هستند.
- تست خودکار اختصاصی برای بسیاری از سناریوهای persistence و outbox هنوز اضافه نشده است؛ پوشش حداقلی helper/parser/paging، lookup/create/update محصول، مسیر `deal-get` سفارش دیدار، تست‌های job/scheduler محصول فاز اصلاحی ۱۳ و تست‌های failure lookup مشتری دیدار اضافه شده‌اند. در 2026-06-02، `DidarSyncService.Infrastructure.Didar.Tests` با ۱۷ تست، `DidarSyncService.Infrastructure.Tests` با ۱۰ تست، و پوشش مرتبط customer resolver در `OrderService.Infrastructure.Tests` با ۲ تست pass شد.
- فاز ۱۰ end-to-end هنوز Done نیست و تا اجرای live دیدار و verification سپیدار نباید آماده rollout فرض شود.
- Correction Phase 11 از نظر auth/envelope/paging/endpoint shape پیاده‌سازی شده است؛ parser اکنون با نمونه live `Response` آرایه‌ای محصول و `Response.List/TotalCount` معامله پوشش تستی دارد.
- Correction Phase 12 برای smokeهای read-only محصول/معامله و write کنترل‌شده محصول با API key واقعی اجرا شده و responseهای sanitize شده ثبت شده‌اند؛ `deal-get` هنوز به شناسه معامله تستی وابسته است.
- فاز اصلاحی ۱۳ باز است و تا verification mapping نهایی readiness دیدار و evidence کامل migration runtime، rollout را block می‌کند. ایمنی cursor، هم‌سطحی job خودکار محصول، ایمنی status readiness production و failure semantics lookup مشتری با پوشش هدفمند پیاده شده‌اند.
- migration runtime در Problem 03 evidence ناقص دارد: خواندن Consul config و Vault secret با HTTP `200` موفق بوده و کلیدهای discovery consumer برای Identity/Sepidar provision شده‌اند؛ rollout تا وقتی DidarSyncService check گذرای Consul discovery نداشته باشد و یک smoke endpoint وابسته به config/secret موفق نشود blocked می‌ماند.

## Architecture Acceptance

- فایل اجرایی پکیج ویندوز از Windows Service lifetime استفاده می‌کند و پس از ثبت توسط bootstrap installer با موفقیت start می‌شود.
- وقتی Vault مقدار `ORDER_BASE_URL` را برمی‌گرداند، مقدار متمرکز نسبت به fallback سازگاری `.env` داخل پکیج اولویت دارد.
- سرویس با ساختار پروژه‌های `Api`، `Application`، `Domain`، `Infrastructure`، `Infrastructure.Sepidar` و `Infrastructure.Didar` ساخته شده و در solution ثبت شده است.
- هیچ DTO اختصاصی دیدار یا سپیدار در Domain/Application استفاده نمی‌شود.
- DI عمومی سرویس، DbContext، repositoryها، jobs و orchestratorهای core را register می‌کند.
- DI سپیدار فقط source/dispatcher و clientهای مرتبط با سپیدار را register می‌کند.
- DI دیدار فقط source/gateway و clientهای مرتبط با دیدار را register می‌کند.
- Product sync فقط پیاده‌سازی `Normal` دارد و هیچ option یا کلاس attribute-based اضافه نمی‌شود.

## Persistence Acceptance

- `DidarSyncDbContext` جداول persistence را در schema `didar` نگاشت می‌کند.
- فقط یک `ProductSnapshot` فعال برای هر provider مجاز است.
- `ProductProjection` حذف‌نشده با `(SnapshotId, ProviderProductCode)` تکراری مجاز نیست.
- `OrderSyncHistory` با status `Success` برای یک `DidarOrderId` تکراری مجاز نیست.
- repositoryهای snapshot، projection، history محصول، history سفارش، webhook، outbox و cursor در DI عمومی ثبت شده‌اند.
- `SyncCursor.Name` و `SyncOutbox(Type, Key)` unique هستند.

## Product Sync Acceptance

- snapshot محصول از سپیدار ساخته و در `ProductSnapshot`/`ProductProjection` ذخیره می‌شود.
- snapshot موفق، snapshot فعال قبلی را archive و projectionهای قبلی را soft-delete می‌کند.
- شکست snapshot وضعیت snapshot جاری را `Failed` می‌کند و خطا را مخفی نمی‌کند.
- source سپیدار full-fetch صفحه‌ای دارد و تا رسیدن به `TotalCount` یا صفحه ناقص ادامه می‌دهد.
- DTOهای سپیدار فقط در `Infrastructure.Sepidar` استفاده می‌شوند و خروجی core فقط `DidarProductSyncInput` است.
- mapper سپیدار قیمت، موجودی، تصویر، دسته، واحد، raw payload و version hash را در مدل core پر می‌کند.
- endpoint دستی `POST /v1/api/products/sync/snapshot` snapshot جدید می‌سازد و payload وضعیت snapshot را برمی‌گرداند.
- job سینک محصول از projection فعال صفحه‌به‌صفحه می‌خواند.
- محصول غیرفعال، بدون code، بدون قیمت معتبر یا بدون موجودی مثبت طبق policy با `Skipped` ثبت می‌شود.
- محصول جدید در دیدار create می‌شود.
- محصول موجود در دیدار با code یکسان update می‌شود.
- محصول با code تکراری در source سپیدار باعث خطای validation snapshot می‌شود.
- هر نتیجه نهایی محصول در `ProductSyncHistory` ثبت می‌شود.
- اجرای دوباره سینک محصول، محصول تکراری در دیدار ایجاد نمی‌کند.
- endpoint دستی `POST /v1/api/products/sync/run` snapshot فعال را با batch id واحد پردازش می‌کند و شمارنده‌های create/update/fail/skip را برمی‌گرداند.
- endpoint دستی `POST /v1/api/products/sync/{code}` فقط projection فعال همان code را پردازش می‌کند و در نبود projection فعال `404` برمی‌گرداند.
- وقتی initial sync در startup فعال باشد، سرویس snapshot محصول مبتنی بر `CatalogService` می‌سازد، projectionهای فعال را یک‌بار به دیدار sync می‌کند و marker پایدار initial sync ثبت می‌کند.
- initial sync در startup بعد از وجود marker کامل initial product sync در `ProductSyncHistory` دوباره اجرا نمی‌شود.
- وقتی scheduled product snapshot فعال باشد، سرویس snapshot/product sync را در زمان محلی و time zone تنظیم‌شده اجرا می‌کند.
- وقتی initial sync در startup و scheduled product snapshot غیرفعال باشند، sync خودکار محصول اجرا نمی‌شود ولی endpointهای دستی همچنان کار می‌کنند.
- پاسخ آرایه‌ای یا envelope صفحه‌ای `CatalogService` بدون exception parse می‌شود و ورودی‌های sync محصول تولید می‌کند.
- snapshot محصول از مسیر `CatalogService` خوانده می‌شود و نباید از URL مستقیم API سپیدار استفاده کند.
- lookup محصول با code از route کاتالوگ `v1/api/Product/ByCode/{code}` استفاده می‌کند.
- requestهای محصول دیدار `apikey` را فقط در query string ارسال می‌کنند.
- lookup محصول دیدار با search رسمی و payload `From`/`Limit`/`Criteria` انجام می‌شود و `Response.List` را می‌خواند.
- create/update محصول دیدار فقط fieldهای رسمی `Product` را می‌فرستد و metadata محلی را به شکل `Product.Fields` ارسال نمی‌کند تا HTTP `400` ناشی از payload metadata پشتیبانی‌نشده رخ ندهد.
- gateway دیدار retry statusهای `429` و `5xx` و rate-limit تنظیم‌شده را رعایت می‌کند.

## Order Sync Acceptance

- source دیدار فاکتورهای تاییدشده را صفحه‌ای از endpoint invoice search تنظیم‌پذیر می‌خواند.
- requestهای فاکتور دیدار `apikey` را فقط در query string ارسال می‌کنند.
- search فاکتور با `From`/`Limit`/`Criteria` انجام می‌شود و parser از `Response.List` و `Response.TotalCount` برای paging استفاده می‌کند.
- DTOهای دیدار سفارش فقط در `Infrastructure.Didar` استفاده می‌شوند و خروجی core فقط `DidarOrderSyncInput` است.
- mapper دیدار شناسه فاکتور، شناسه اختیاری معامله، status تایید، مشتری، آدرس، مبالغ، آیتم‌ها و raw payload را در مدل core پر می‌کند.
- search فاکتور دیدار `Criteria` خالی به provider می‌فرستد؛ statusهای فاکتور تاییدشده و فیلتر cursor بعد از پاسخ provider در خود سرویس اعمال می‌شوند.
- parsing فاکتور دیدار fieldهای PascalCase و nested مربوط به محصول/مشتری/آدرس را که برای شکل‌های live response دیدار لازم است می‌پذیرد.
- فاکتورهای خارج از `DidarApi:ApprovedInvoiceStatuses` از خروجی source حذف می‌شوند.
- وقتی status فاکتور تاییدشده وجود ندارد و `DidarApi:AllowAllOrderStatuses=false` است، fetch فاکتور خروجی خالی می‌دهد و `SyncCursor` را جلو نمی‌برد.
- startup در production وقتی `DidarApi:ApprovedInvoiceStatuses` خالی باشد یا `DidarApi:AllowAllOrderStatuses=true` باشد fail-fast می‌شود.
- وقتی `changedAfter` ورودی وجود ندارد، fetch فاکتور جدید به ظرفیت قابل پردازش باقی‌مانده محدود می‌شود و `SyncCursor` فقط بعد از رسیدن هر فاکتور fetch شده به `Success` یا `Skipped` جلو می‌رود تا فاکتور fetch شده ولی failed جا نیفتد.
- با ۲۵۰ سفارش جدید و `DidarSync:OrderSync:MaxOrdersPerRun=100`، سه اجرای job همه ۲۵۰ سفارش را بدون gap پردازش می‌کند.
- readهای retry/manual با id cursor را جلو نمی‌برند.
- fetch سفارش با id برای retry/manual بدون تغییر cursor انجام می‌شود.
- job سفارش تا وجود snapshot فعال و کامل‌شده محصول صبر می‌کند، مگر gate با تنظیمات غیرفعال شود.
- job سفارش هم سفارشات جدید دیدار و هم retry candidates را پردازش می‌کند.
- بعد از تکمیل batch اولیه محصول بدون row ناموفق، job سفارش می‌تواند فاکتورهای تاییدشده دیدار را با HTTP احرازشده به `OrderService` dispatch کند تا `OrderService` write سپیدار را انجام دهد.
- کلاینت M2M با شناسه `didarsync-service` شامل `order.write` است و DidarSync برای فراخوانی‌های احرازشده `CatalogService` و `OrderService` مقدار `catalog.read order.write` را درخواست می‌کند.
- `DidarOrderSyncJob` با `DataSyncExtension` و نام `DidarOrderSync` ثبت شده است.
- غیرفعال بودن `DidarSync:Jobs:EnableOrderSyncJob` اجرای job سفارش را متوقف می‌کند.
- اگر `DidarSync:OrderSync:RequireActiveProductSnapshot=true` باشد، job و endpoint تک‌سفارش بدون snapshot فعال محصول dispatch انجام نمی‌دهند.
- retry candidates فقط تا سقف `DidarSync:OrderSync:RetryCount` دوباره پردازش می‌شوند.
- دریافت فاکتور جدید دیدار به ظرفیت باقی‌مانده `MaxOrdersPerRun` بعد از retry candidateها محدود است و cursor فقط روی فاکتورهایی جلو می‌رود که با `Success` یا `Skipped` تمام شده‌اند.
- dispatch مستقیم سفارش سپیدار در DidarSyncService غیرفعال است.
- DidarSyncService سفارش‌ها را با `BasketId` قطعی بر اساس شناسه فاکتور دیدار به `OrderService` dispatch می‌کند تا rerun باعث duplicate در سپیدار نشود.
- DidarSyncService endpointهای مستقیم سفارش/customer/quotation سپیدار یا secretهای مستقیم سپیدار را نمی‌خواند.
- خطای موقت دیدار/`CatalogService` با `Failed` و اطلاعات retryable ثبت می‌شود.
- هر تلاش سفارش در `OrderSyncHistory` ثبت می‌شود.
- cursor فقط بعد از پردازش موفق batch یا طبق policy قطعی فاز سفارش جلو می‌رود.
- endpoint دستی `POST /v1/api/orders/sync/run` batch سفارش را اجرا و شمارنده‌های success/fail/skip/notmapped را برمی‌گرداند.
- endpoint دستی `POST /v1/api/orders/sync/{didarOrderId}` سفارش مشخص را بدون جلو بردن cursor دریافت و پردازش می‌کند.

## Outbox Acceptance

- outbox processor فقط وقتی `DidarSync:Outbox:Enabled=true` باشد اجرا می‌شود.
- آخرین historyهای failed محصول تا سقف `DidarSync:ProductSync:RetryCount` به outbox با type `ProductSyncByCode` seed می‌شوند.
- آخرین historyهای retryable سفارش تا سقف `DidarSync:OrderSync:RetryCount` به outbox با type `OrderSyncByDidarOrderId` seed می‌شوند.
- وقتی `DidarSync:Jobs:EnableOrderSyncJob=true` باشد، order outbox پردازش نمی‌شود و retry سفارش با job پیوسته انجام می‌شود.
- product/order outbox تا قبل از تکمیل initial product sync marker مبتنی بر `ProductSyncHistory.HasCompletedInitialSyncAsync` defer می‌شود.
- تشخیص marker اولیه فقط آخرین batch اولیه محصول را وقتی قبول می‌کند که row نهایی `Created`، `Updated` یا `Skipped` داشته باشد و هیچ row `Pending`، `Processing` یا `Failed` نداشته باشد.
- processor برای هر item due، lock زمانی می‌گیرد و فقط item lock شده را اجرا می‌کند.
- failure outbox با status `Failed`، پیام خطا، stack trace و `NextAttemptAt` با backoff نمایی ثبت می‌شود.
- success outbox با status `Succeeded` و `CompletedAt` ثبت می‌شود.
- `GET /v1/api/outbox` آیتم‌های outbox را با فیلتر اختیاری status و limit برمی‌گرداند.
- `POST /v1/api/outbox/{id}/retry` آیتم را به `Pending` برمی‌گرداند و lock/completed state را پاک می‌کند.
- نبود contract قطعی webhook/event inbound در این فاز نباید باعث اضافه شدن endpoint provider-specific حدسی شود.

## Runtime Acceptance

- build داکر imageهای پایه .NET را از رجیستری داخلی Nexus با `DOCKER_REGISTRY` می‌گیرد.
- restore داکر از source داخلی Nexus با `NuGet.config` و build arg مربوط به `NUGET_SOURCE` استفاده می‌کند.
- Docker Compose مقدارهای build arg یعنی `DOCKER_REGISTRY` و `NUGET_SOURCE` را ارسال می‌کند و DidarSyncService را روی پورت `5276` map می‌کند.
- startup در نبود دیتابیس در حلقه retry باقی می‌ماند و بعد از آماده شدن DB ادامه می‌دهد.
- event bus یا broker در خطای موقت باعث terminate فرایند نمی‌شود.
- outbox خطاهای retryable محصول و سفارش را دوباره اجرا می‌کند.
- endpointهای عملیاتی با JWT و policyهای اختصاصی read/write محافظت می‌شوند.
- endpointهای write محصول، سفارش و retry outbox به scope `didarsync.write` یا نقش `SuperAdmin` نیاز دارند.
- endpoint خواندن outbox با scope `didarsync.read`، scope `didarsync.write` یا نقش `SuperAdmin` مجاز است.
- HttpClient داخلی سپیدار از `ServiceAuthExtension.AddServiceAuth` برای تزریق توکن M2M استفاده می‌کند.
- EventBus و bridge اعتبارسنجی توکن event در composition root ثبت می‌شوند و تا وقتی مصرف event فعال نشده، سرویس را به broker وابسته سخت نمی‌کنند.
- cleanup دوره‌ای طبق `DidarSync:Cleanup` رکوردهای قدیمی product history، order history ناموفق/غیرموفق، webhook history و outbox موفق را حذف می‌کند.
- cleanup رکوردهای موفق سفارش را حذف نمی‌کند تا duplicate order در سپیدار ساخته نشود.
- swagger سرویس با عنوان `DidarSyncService API` فعال است.
- health endpoint بدون نیاز به auth وضعیت پایه سرویس را برمی‌گرداند.
- startup production در نبود readiness filter سفارش دیدار fail-fast می‌شود یا order dispatch را با پیام غیرحساس روشن غیرفعال می‌کند.
- migration runtime فقط با read موفق Consul زیر prefix فعال DidarSync، read موفق Vault با status `200`، verification مقدارهای merge شده در `IConfiguration`، check passing در Consul service discovery و یک smoke endpoint وابسته به config/secret پذیرفته می‌شود.
- اگر دسترسی واقعی Consul/Vault/discovery موجود نباشد، migration در وضعیت `Blocked/Incomplete` می‌ماند و مقدارهای local لازم برای اجرای سرویس حذف نمی‌شوند.

## Documentation Acceptance

- هر فاز پیاده‌سازی، `changelog.fa.md` را بروزرسانی می‌کند.
- اگر contract جدیدی کشف شود، `contracts.fa.md` قبل از merge همان فاز بروزرسانی می‌شود.
- اگر رفتار runtime تغییر کند، `overview.fa.md` و `acceptance.fa.md` همزمان اصلاح می‌شوند.
- checklist فاز مربوطه در `phases/00-roadmap.fa.md` بروزرسانی می‌شود.
- تغییرات فاز اصلاحی ۱۳ باید `overview.fa.md`، `contracts.fa.md`، `acceptance.fa.md`، `changelog.fa.md`، README و جفت انگلیسی آن‌ها را همزمان نگه دارد.

## Didar Sandbox Verification Acceptance

- smoke runner دیدار API key را فقط از env می‌خواند و مقدار secret را در repo یا خروجی ذخیره نمی‌کند.
- smoke read-only محصول، `ProductSearchEndpoint` را با payload `From`/`Limit`/`Criteria` اجرا و response sanitize شده ثبت می‌کند.
- smoke read-only فاکتور، `InvoiceSearchEndpoint` را با payload `From`/`Limit`/`Criteria` اجرا می‌کند و قبل از rollout production یک response sanitize شده از فاکتور تاییدشده ثبت می‌کند.
- اجرای read-only در تاریخ 2026-05-30 برای `product-search` و `deal-search` با HTTP 200 ثبت شده است.
- smoke خواندن معامله با id فقط وقتی `DIDAR_SMOKE_DEAL_ID` تنظیم شده باشد اجرا می‌شود.
- smoke write محصول فقط وقتی `DIDAR_SMOKE_ENABLE_WRITE=true` باشد اجرا می‌شود.
- اجرای write در تاریخ 2026-05-30 برای `product-save` با payload رسمی `Product`، `ProductCategoryId` معتبر و HTTP 200 ثبت شده است.
- خروجی‌های smoke در `docs/specs/integration-samples/` با پسوند `.sanitized.json` ثبت می‌شوند.
- نتیجه summary بدون query string و بدون API key ذخیره می‌شود.
- نبود envهای الزامی یا خطای شبکه/API، خروجی sanitize شده و exit code غیرموفق تولید می‌کند و secret را در فایل‌ها یا console leak نمی‌کند.

## End-To-End Rollout Acceptance

- live product search و invoice search دیدار با API key واقعی باید موفق شوند و responseهای sanitize شده در `docs/specs/integration-samples/` ثبت شوند؛ sampleهای فعلی deal-search فقط evidence تاریخی discovery هستند.
- mapping نهایی fieldهای محصول، معامله/سفارش، مشتری، آدرس، line item، مبالغ و status/marker از نمونه‌های sandbox استخراج و در `contracts.fa.md` ثبت شده است.
- product sync کامل سپیدار به دیدار حداقل برای یک محصول تستی create/update را بدون duplicate انجام داده است.
- order sync کامل دیدار به سپیدار حداقل برای یک سفارش/معامله تستی dispatch موفق را بدون duplicate در rerun انجام داده است.
- تنظیمات محیطی نهایی شامل endpointها، secret/envها، rate limit، batch size، retention، status/marker دیدار و policyهای سپیدار مستند شده‌اند.
- write path موازی integration رسمی دیدار-سپیدار برای همان tenant/company و همان دامنه سفارش‌ها غیرفعال یا جدا شده است.
- cleanup رکوردهای واجد شرایط قدیمی‌تر از ۲۴ ساعت را batch‌شده حذف می‌کند و recovery model نوع `SIMPLE` فقط روی دیتابیس DidarSync اعمال می‌شود.
- cleanup snapshotهای غیرفعال محصول و projectionهای آن‌ها را بعد از ۲۴ ساعت حذف می‌کند و snapshot فعال باقی می‌ماند.

## Last Updated

- 2026-06-02
