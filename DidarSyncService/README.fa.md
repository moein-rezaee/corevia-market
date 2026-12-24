[English](./README.md) | [فارسی](./README.fa.md)

# DidarSyncService

> ⚠️ **منسوخ‌شده (DEPRECATED)** — DidarSyncService با provider دیدار توی ریپوی `corevia-sync` جایگزین شده. هیچ فیچر جدیدی اینجا اضافه نکنید. این سرویس در یک پاک‌سازی بعدی، بعد از اینکه corevia-sync کاملاً جایگزینش شد، از corevia-market حذف خواهد شد. برای پیاده‌سازی فعال به corevia-sync مراجعه کنید.
>
> (۲۰۲۶-۰۹-۱۸) این سرویس همچنین دیگر بخشی از پلتفرم فعال Market نیست. هیچ job بیلد/دیپلوی در `.gitlab-ci.yml` براش وجود نداره و نباید برای پروداکشن روش حساب کرد. بدون تصمیم صریح برای فعال‌سازی دوباره، هیچ اتصال CI/CD جدیدی براش اضافه نشه.

سرویس اختصاصی همگام‌سازی بین داده سپیدارِ پشت `CatalogService` و دیدار.

## Purpose

`DidarSyncService` مالک مسیر عملیاتی همگام‌سازی محصول از `CatalogService` به دیدار و ارکستریشن سفارش‌های دیدار برای دامنه tenant/company پیکربندی‌شده است.

## Scope

- جهت محصول: داده محصول سپیدار از مسیر `CatalogService` به دیدار.
- جهت سفارش: دیدار به سپیدار.
- مدل محصول: فقط `Normal`؛ sync مربوط به attribute، والد/فرزند، variation و term خارج از scope است.
- rollout تا تکمیل فاز اصلاحی ۱۳ و evidence end-to-end فاز ۱۰ block است.

## Prerequisites

- PostgreSQL یا provider تنظیم‌شده در `DidarSyncDb` در دسترس باشد.
- تنظیم endpointهای `CatalogService` و دیدار موجود باشد.
- مقدارهای bootstrap مربوط به JWT، ServiceAuth، Consul و Vault برای محیط هدف موجود باشد.
- write pathهای موازی integration رسمی دیدار-سپیدار غیرفعال یا با marker/دامنه داده جدا شده باشند.

## مسئولیت‌ها

- دریافت محصولات از `CatalogService` و upsert محصول در دیدار.
- دریافت سفارشات از دیدار و dispatch آن‌ها به `OrderService`؛ ایجاد مستقیم سفارش/فاکتور در سپیدار توسط DidarSyncService غیرفعال است.
- نگه‌داری snapshot/projection محصولات `CatalogService` برای اجرای کامل و قابل resume سینک محصول.
- اجرای سینک محصول فقط به‌صورت `Normal`؛ منطق attribute، والد/فرزند و variation وجود ندارد.
- اجرای job دوره‌ای سفارش با `DataSyncExtension` و endpointهای دستی سفارش.
- ثبت تاریخچه محصول، سفارش، webhook/event و outbox برای retry و audit.
- سخت‌سازی runtime شامل retry startup دیتابیس، JWT policy، ServiceAuth برای upstream داخلی و cleanup retention.
- جداسازی core orchestration از آداپترهای بیرونی.
- استفاده از ServiceAuth برای ارتباطات داخلی با `CatalogService`.
- استفاده از احراز هویت اختصاصی دیدار فقط داخل آداپتر Didar.

## OpenSpect

- [راهنمای OpenSpect](./docs/specs/README.fa.md)
- [نمای کلی](./docs/specs/overview.fa.md)
- [قراردادها](./docs/specs/contracts.fa.md)
- [پذیرش](./docs/specs/acceptance.fa.md)
- [تغییرات](./docs/specs/changelog.fa.md)
- [نقشه فازها](./docs/specs/phases/00-roadmap.fa.md)
- [فاز اصلاحی ۱۳ - صحت sync و مهاجرت runtime](./docs/specs/phases/13-sync-correctness-and-runtime-migration.fa.md)

## قاعده پیاده‌سازی مرحله‌ای

هر مرحله باید در یک کانتکست قابل انجام باشد: ابتدا فقط فایل‌ها و contractهای همان فاز، سپس تست‌های همان فاز، و در انتها بروزرسانی OpenSpect همان فاز.

## endpointهای عملیاتی فعلی

- `POST /v1/api/products/sync/snapshot`
- `POST /v1/api/products/sync/run`
- `POST /v1/api/products/sync/{code}`
- `POST /v1/api/orders/sync/run`
- `POST /v1/api/orders/sync/{didarOrderId}`
- `GET /v1/api/outbox`
- `POST /v1/api/outbox/{id}/retry`

## Configuration

- `JWT_SECRET` یا `Jwt:Secret` برای فعال شدن JWT الزامی است.
- مهاجرت runtime تا وقتی evidence واقعی read-back از Consul، Vault و Consul service discovery برای این سرویس وجود نداشته باشد کامل نیست.
- مقدارهای `.env` محلی در دوره migration فقط bootstrap و fallback سازگاری هستند؛ secretها فقط بعد از verification provider باید به Vault منتقل و از mirror محلی حذف شوند.
- `DidarSync:Startup:RetryDelaySeconds` فاصله retry اتصال دیتابیس در startup است.
- `DidarSync:Cleanup:*` retention داده‌های history/outbox/webhook را کنترل می‌کند.
- `DidarApi:ProductCategoriesEndpoint` برای خواندن گروه‌های محصول دیدار استفاده می‌شود.
- `DidarApi:DefaultProductCategoryId` گروه پیش‌فرض write محصول در دیدار است.
- `DidarApi:InvoiceSearchEndpoint` و `DidarApi:InvoiceGetEndpoint` منبع فاکتورهای تاییدشده دیدار هستند که به سفارش سپیدار تبدیل می‌شوند.
- `DidarApi:ApprovedInvoiceStatuses` باید statusهای فاکتور تاییدشده production را مشخص کند. status معامله readiness معتبر برای سفارش سپیدار نیست. `DidarApi:AllowAllOrderStatuses=true` فقط برای تست کنترل‌شده غیر production است و در production رد می‌شود.
- `ServiceAuth:*` برای فراخوانی‌های داخلی مثل Identity، `CatalogService` و `OrderService` استفاده می‌شود.
- `ServiceAuth:Scope` باید شامل `catalog.read order.write` باشد تا خواندن محصول از `CatalogService` و write سفارش در `OrderService` هر دو مجاز باشند.
- `ServiceDiscovery:Services:Identity` و `ServiceDiscovery:Services:Order` هدف اصلی runtime برای فراخوانی‌های داخلی هستند؛ `IDENTITY_BASE_URL` و `ORDER_BASE_URL` به عنوان fallback سازگاری باقی می‌مانند.
- `CATALOG_BASE_URL` fallback سازگاری برای خواندن محصول از `CatalogService` است.
- `SEPIDAR_BASE_URL`، credentialهای مستقیم سپیدار و endpointهای مستقیم API سپیدار تنظیم runtime معتبر برای DidarSyncService نیستند.

## وضعیت اصلاحیه فعلی

- فاز اصلاحی ۱۳ باز است و قبل از rollout باید تکمیل شود.
- ایمنی cursor فاکتور دیدار، jobهای خودکار startup/schedule محصول و validation امن فاکتور تاییدشده در production با پوشش هدفمند پیاده شده‌اند؛ checkpoint فقط بعد از تمام شدن فاکتور fetch شده با `Success` یا `Skipped` جلو می‌رود.
- read-back کانفیگ/secret بعد از cleanup تایید کرد که `CatalogSync:*` و `ProductSourceProvider=CatalogService` در Consul وجود دارند و کلیدهای مستقیم سپیدار/portal اتصال Didar-Sepidar از مسیر Vault سرویس DidarSync حذف شده‌اند.

## Run / Usage

- فایل compose سرویس در `DidarSyncService/docker-compose.yml` قرار دارد.
- اجرای سرویس از ریشه ریپو: `docker compose -f DidarSyncService/docker-compose.yml up -d --build didarsyncservice`
- سرویس روی پورت داخلی `5276` اجرا می‌شود و از میزبان با `http://localhost:5276/health` قابل بررسی است.

## Validation / Verification

- برای پوشش فعلی آداپتر دیدار، `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` اجرا شود.
- بعد از تغییرات مستندات، `scripts/docs/audit.sh` اجرا شود.
- تکمیل migration runtime نیازمند read موفق Consul، read موفق Vault با status `200`، check passing در Consul discovery، verification مقدارهای merge شده در `IConfiguration` و یک smoke endpoint وابسته به config/secret است.

## Troubleshooting

- اگر سفارش‌ها skip شده به نظر رسیدند، `didar.SyncCursor` را با rowهای `Success`/`Skipped` در `didar.OrderSyncHistory` مقایسه کنید و مطمئن شوید status فاکتور منبع در `DidarApi:ApprovedInvoiceStatuses` وجود دارد.
- اگر outbox محصول idle بود، rowهای failed در `ProductSyncHistory`، سقف retry و آیتم‌های due در `SyncOutbox` را بررسی کنید؛ outbox سفارش همچنان منتظر marker پایدار initial product sync می‌ماند.
- اگر runtime config load نشد، مطمئن شوید `AddConfigLoaderExtension(...)` قبل از options binding اجرا می‌شود و prefix/path provider را بدون log کردن secretها بررسی کنید.

## Change Log

- 2026-06-02: payload write محصول دیدار اصلاح شد، lookup محصول دیدار exact-match شد، مقدار `UnitPrice` برای validation دیدار نرمال شد، سفارش‌های بک‌گراند به تکمیل initial product sync وابسته شدند، dispatch سفارش از مسیر `OrderService` انجام شد، تکمیل initial sync سخت‌گیرانه شد و نسخه سرویس به 0.1.18 افزایش یافت.
- 2026-06-03: readiness سینک سفارش از status معامله به فاکتور تاییدشده دیدار تغییر کرد، مالکیت checkpoint سفارش اصلاح شد، scopeهای service-auth هم‌راستا شدند و نسخه سرویس به 0.1.23 افزایش یافت.
- 2026-06-04: lookup/update محصول و replay مربوط به outbox محصول اصلاح شد تا upsertهای failed محصول دیدار بدون انتظار برای marker تکمیل initial product sync دوباره retry شوند و نسخه سرویس به 0.1.24 افزایش یافت.
- 2026-06-02: failure semantics مربوط به lookup مشتری در Problem 05 فاز اصلاحی ۱۳ پیاده شد و نسخه سرویس به 0.1.8 افزایش یافت.
- 2026-06-02: وابستگی SepidarGateway از مسیر runtime سپیدار در DidarSync حذف شد و نسخه سرویس به 0.1.10 افزایش یافت.
- 2026-06-01: wiring مربوط به ServiceDiscovery برای مصرف‌کننده‌های Identity/Sepidar اضافه شد، نسخه سرویس به 0.1.6 افزایش یافت، و evidence ناقص Problem 03 ثبت شد.
- 2026-05-31: README با فاز اصلاحی ۱۳ و بخش‌های الزامی documentation governance هم‌راستا شد.

## Ownership

- Owner: DidarSyncService / Platform Engineering.
