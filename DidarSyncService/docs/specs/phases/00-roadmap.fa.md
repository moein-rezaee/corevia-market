[English](./00-roadmap.md) | [فارسی](./00-roadmap.fa.md)

# DidarSyncService Implementation Roadmap

این roadmap برای پیاده‌سازی مرحله‌ای طراحی شده است. هر فاز باید در یک کانتکست مستقل قابل انجام باشد و با بروزرسانی OpenSpect همان فاز تمام شود.

## Current Status Summary - 2026-05-31

- فازهای ۰۱ تا ۰۹ در کد پیاده‌سازی شده‌اند و مستندات همان فازها بروزرسانی شده‌اند، اما برای بیشتر این فازها تست خودکار اختصاصی سرویس اضافه نشده و در چند فاز build اجرایی ثبت نشده است.
- فاز ۱۰ هنوز کامل نشده است. ابزار smoke دیدار در فاز ۱۲ بخشی از نیاز E2E دیدار را پوشش می‌دهد، اما smoke/تست end-to-end کامل محصول و سفارش با سپیدار و دیدار هنوز مانده است.
- Correction Phase 11 از نظر شکل فنی API دیدار پیاده‌سازی شده است: auth با `apikey`، envelope `Response`، paging با `From`/`Limit` و endpointهای product/deal تنظیم‌پذیر شده‌اند.
- Correction Phase 11 تست‌های unit حداقلی برای request builder، envelope parser، `Response` آرایه‌ای محصول، paging order source، مسیر `deal-get`/manual retry و lookup/create/update محصول دارد و پروژه `DidarSyncService.Infrastructure.Didar.Tests` با ۱۱ تست pass شده است.
- Correction Phase 11 از نظر mapping قطعی سفارش هنوز کامل محسوب نمی‌شود، چون Criteria واقعی معامله/status و fieldهای line/customer/address باید با نمونه دارای داده فاز ۱۲/۱۰ نهایی شوند.
- Correction Phase 12 live برای `product-search`، `deal-search`، `product-categories` و `product-save` با HTTP 200 اجرا و خروجی sanitize شده ثبت شده است؛ `deal-get` هنوز به شناسه معامله تستی وابسته است.

## Phase 01 - Service Scaffold

Status: Completed - 2026-05-28

### Goal

ساخت اسکلت سرویس و composition root بدون منطق business.

### Deliverables

- پروژه‌های `DidarSyncService.Api`، `Application`، `Domain`، `Infrastructure`، `Infrastructure.Sepidar` و `Infrastructure.Didar`.
- `Program.cs` با logging، swagger، auth placeholder، health و DI پایه.
- `appsettings.json` با گروه‌های `DidarSync`، `DidarSyncDb`، `SepidarSync`، `DidarApi`، `ServiceAuth` و `EventBus`.
- `Dockerfile` و در صورت نیاز entry در compose/build tooling.
- پروژه‌ها به `Corevia.sln` اضافه شدند.
- تست build یا حداقل compile solution انجام شد.

### Spec Update

- `contracts.fa.md`: contract نهایی DI و config ثبت شد.
- `changelog.fa.md`: تکمیل فاز ثبت شد.

### Done

- سرویس بالا می‌آید و `GET /v1/api/health` پاسخ می‌دهد.
- swagger با عنوان `DidarSyncService API` باز می‌شود.

## Phase 02 - Domain And Persistence

Status: Completed - 2026-05-28

### Goal

تعریف مدل‌های دامنه، enumها، repository ports و schema دیتابیس.

### Deliverables

- entityهای `ProductSnapshot`، `ProductProjection`، `ProductSyncHistory`، `OrderSyncHistory`، `WebhookHistory`، `SyncOutbox` و `SyncCursor` اضافه شدند.
- enumهای status محصول، status سفارش، نوع/status outbox، status snapshot و status webhook اضافه شدند.
- `DidarSyncDbContext` با schema `didar` اضافه و در DI ثبت شد.
- migration اولیه `20260528000001_InitialDidarPersistence` اضافه شد.
- repositoryهای core برای snapshot، projection، history محصول/سفارش، webhook، outbox و cursor اضافه و register شدند.
- test infrastructure اختصاصی برای این سرویس هنوز وجود ندارد؛ در این فاز constraintها در EF model/migration تعریف شدند.

### Spec Update

- `contracts.fa.md`: schema، unique keyها، فیلدهای history.
- `acceptance.fa.md`: معیارهای persistence.
- `changelog.fa.md`: ثبت تکمیل فاز.

### Done

- migration ساخته شده و DbContext بدون خطا initialize می‌شود.
- constraints از duplicate product projection و duplicate successful order جلوگیری می‌کنند.
- verification اجرایی build/migration در این فاز به درخواست کاربر انجام نشد.

## Phase 03 - Sepidar Product Source And Snapshot

Status: Completed - 2026-05-28

### Goal

خواندن محصولات سپیدار، mapping به مدل core و ساخت snapshot/projection.

### Deliverables

- `ISepidarProductSource` با مسیرهای full snapshot، batch و تک‌محصول اضافه شد.
- DTOهای سپیدار فقط در `Infrastructure.Sepidar` تعریف شدند و به core نشت نمی‌کنند.
- mapper سپیدار به `DidarProductSyncInput` اضافه شد و raw payload/version hash را نگه می‌دارد.
- `IProductSnapshotBuilder` و پیاده‌سازی `ProductSnapshotBuilder` اضافه شد.
- endpoint دستی `POST /v1/api/products/sync/snapshot` اضافه شد.
- validation duplicate code در snapshot builder اضافه شد.

### Spec Update

- `contracts.fa.md`: contract قطعی source سپیدار، mapping و endpoint snapshot.
- `acceptance.fa.md`: سناریوهای snapshot فاز سوم.
- `changelog.fa.md`: ثبت تکمیل فاز.

### Done

- snapshot موفق فعال می‌شود.
- خطای fetch یا duplicate code snapshot را `Failed` می‌کند.
- هیچ logic مربوط به attribute/variation وارد نشده است.
- verification اجرایی build به درخواست کاربر انجام نشد.

## Phase 04 - Didar Product Gateway And Normal Product Sync

Status: Completed - 2026-05-28

### Goal

upsert محصولات snapshot شده در دیدار با idempotency بر اساس code/SKU.

### Deliverables

- `IDidarProductGateway` اضافه شد.
- client دیدار با auth، retry و rate-limit قابل تنظیم اضافه شد.
- orchestrator محصول فقط برای sync نوع `Normal` اضافه شد.
- endpointهای `POST /v1/api/products/sync/run` و `POST /v1/api/products/sync/{code}` اضافه شدند.
- ثبت `ProductSyncHistory` برای create/update/skip/fail اضافه شد.
- تست خودکار اختصاصی برای این سرویس هنوز اضافه نشده است.

### Spec Update

- `contracts.fa.md`: contract gateway دیدار، orchestrator محصول و endpointهای sync.
- `acceptance.fa.md`: سناریوهای product sync فاز چهارم.
- `changelog.fa.md`: ثبت تکمیل فاز.

### Done

- محصول جدید create و محصول موجود update می‌شود.
- اجرای دوباره سینک محصول duplicate نمی‌سازد.
- skipها و failها history دارند.
- verification اجرایی build به درخواست کاربر انجام نشد.

## Phase 05 - Didar Order Source

Status: Completed - 2026-05-28

### Goal

دریافت سفارشات جدید و retryable از دیدار و mapping به مدل core.

### Deliverables

- `IDidarOrderSource` اضافه شد.
- مدل core سفارش شامل `DidarOrderSyncInput`، customer، address و line اضافه شد.
- DTOهای دیدار فقط در `Infrastructure.Didar` تعریف شدند.
- adapter دیدار سفارشات را صفحه‌ای از endpoint تنظیم‌پذیر می‌خواند و به مدل core map می‌کند.
- cursor خواندن سفارشات با `SyncCursor` و نام تنظیم‌پذیر `DidarApi:OrderCursorName` اضافه شد.
- فیلتر statusهای مجاز با `DidarApi:AllowedOrderStatuses` اضافه شد.
- fetch تک/چند سفارش با id برای retry/manual مسیرهای آینده آماده شد.
- تست خودکار paging/cursor/status filtering هنوز اضافه نشده است.

### Spec Update

- `contracts.fa.md`: contract قطعی order source و cursor.
- `acceptance.fa.md`: سناریوهای fetch سفارش.
- `changelog.fa.md`: ثبت تکمیل فاز.

### Done

- سفارشات جدید بعد از cursor دریافت می‌شوند.
- سفارشات خارج از status مجاز پردازش نمی‌شوند.
- verification اجرایی build به درخواست کاربر انجام نشد.

## Phase 06 - Sepidar Order Dispatcher

Status: Completed - 2026-05-28

### Goal

ایجاد سفارش/فاکتور سپیدار از سفارش دیدار.

### Deliverables

- `ISepidarOrderDispatcher` اضافه شد.
- مدل خروجی `SepidarOrderDispatchResult` و exception نگاشت `SepidarOrderDispatchMappingException` اضافه شد.
- dispatcher سپیدار مشتری را با phone/email resolve می‌کند، در صورت تنظیم create می‌کند و در نبود mapping خطای `NotMapped`-ready می‌دهد.
- SKUهای سفارش با `ISepidarProductSource.FetchProductByCodeAsync` به item ref سپیدار resolve می‌شوند.
- currency، sale type، stock، endpointهای customer/quotation و policy ساخت مشتری در `SepidarSync` تنظیم‌پذیر شدند.
- create quotation سپیدار از endpoint تنظیم‌پذیر انجام می‌شود و provider idهای سفارش/فاکتور/مشتری به business id تبدیل می‌شوند.
- تست خودکار success، missing SKU، customer mapping failure و upstream failure هنوز اضافه نشده است.

### Spec Update

- `contracts.fa.md`: contract قطعی dispatch سفارش سپیدار.
- `acceptance.fa.md`: سناریوهای ایجاد سفارش.
- `changelog.fa.md`: ثبت تکمیل فاز.

### Done

- سفارش معتبر در سپیدار ایجاد می‌شود.
- سفارش نامعتبر `NotMapped` می‌شود و duplicate موفق ایجاد نمی‌شود.
- duplicate موفق همچنان با unique constraint تاریخچه سفارش و orchestrator فاز ۷ enforce می‌شود؛ dispatcher فاز ۶ فقط create را انجام می‌دهد.
- verification اجرایی build به درخواست کاربر انجام نشد.

## Phase 07 - Continuous Order Sync Job

Status: Completed - 2026-05-28

### Goal

اجرای پیوسته سینک سفارشات دیدار به سپیدار با retry.

### Deliverables

- `IDidarOrderSyncOrchestrator` اضافه شد.
- `DidarOrderSyncOrchestrator` سفارش‌های جدید و retry candidates را با batch id واحد پردازش می‌کند.
- `DidarOrderSyncJob` با `DataSyncExtension` اضافه شد و با `DidarSync:Jobs:EnableOrderSyncJob` کنترل می‌شود.
- gate تکمیل product sync بر اساس وجود snapshot فعال محصول اضافه شد و با `DidarSync:OrderSync:RequireActiveProductSnapshot` قابل کنترل است.
- retry candidates از `OrderSyncHistory` خوانده می‌شوند و تا سقف `DidarSync:OrderSync:RetryCount` دوباره پردازش می‌شوند.
- endpoint دستی `POST /v1/api/orders/sync/run` و `POST /v1/api/orders/sync/{didarOrderId}` اضافه شد.
- تنظیمات `DidarSync:OrderSync` و `DataSync:Jobs:DidarOrderSync` اضافه شد.
- تست خودکار اختصاصی برای job/orchestrator سفارش هنوز اضافه نشده است.

### Spec Update

- `overview.fa.md`: flow نهایی سفارش و رفتار فاز ۷.
- `contracts.fa.md`: contract orchestrator/job سفارش، retry و endpointها.
- `acceptance.fa.md`: سناریوهای job سفارش.
- `changelog.fa.md`: ثبت تکمیل فاز.

### Done

- سفارشات جدید و ناموفق/ناتمام در هر چرخه بررسی می‌شوند.
- success/skipped/notmapped/failed به‌درستی در history ثبت می‌شود.
- duplicate موفق با `HasBeenSyncedAsync` و unique constraint تاریخچه سفارش دوباره در سپیدار create نمی‌شود.
- verification اجرایی build به درخواست کاربر انجام نشد.

## Phase 08 - Outbox And Webhook/Event Fallback

Status: Completed - 2026-05-28

### Goal

پشتیبانی از retry قابل اتکا و defer کردن رویدادهای زودهنگام.

### Deliverables

- outbox repository برای list، due، lock، success/fail و retry دستی کامل شد.
- `DidarSyncOutboxHostedService` اضافه شد و با `DidarSync:Outbox:Enabled` کنترل می‌شود.
- seed retry از آخرین historyهای failed محصول و retryable سفارش اضافه شد.
- پردازش product/order outbox تا تکمیل initial product sync marker مبتنی بر `ProductSyncHistory.HasCompletedInitialSyncAsync` defer می‌شود.
- وقتی job پیوسته سفارش فعال است، order outbox پردازش نمی‌شود تا دو retry engine همزمان روی سفارش کار نکنند.
- webhook/event controller جدید اضافه نشد چون contract قطعی inbound event برای دیدار/سپیدار در این فاز وجود ندارد.
- endpointهای `GET /v1/api/outbox` و `POST /v1/api/outbox/{id}/retry` اضافه شدند.

### Spec Update

- `overview.fa.md`: رفتار outbox و defer فاز ۸.
- `contracts.fa.md`: outbox item types، hosted processor، retry policy و endpointها.
- `acceptance.fa.md`: سناریوهای outbox.
- `changelog.fa.md`: ثبت تکمیل فاز.

### Done

- خطاهای retryable دوباره اجرا می‌شوند.
- کارهای قبل از marker اولیه از بین نمی‌روند.
- verification اجرایی build به درخواست کاربر انجام نشد.

## Phase 09 - Runtime Hardening

Status: Completed - 2026-05-28

### Goal

هم‌سطح کردن سرویس با قواعد runtime سرویس‌های موجود.

### Deliverables

- startup DB retry-until-ready با `DidarSyncStartupDependencyInitializer` اضافه شد.
- initializer دیتابیس، migrationهای pending را قبل از ادامه startup اعمال می‌کند و خطاهای اتصال دیتابیس را با delay تنظیم‌پذیر retry می‌کند.
- `JwtSecurityExtension` در composition root فعال شد و policyهای `DidarSyncRead` و `DidarSyncWrite` برای endpointهای عملیاتی جدا شدند.
- `ServiceAuthExtension` برای upstream داخلی سپیدار فعال شد و HttpClient نام‌دار `SepidarSync` هدر M2M را از `AddServiceAuth` می‌گیرد.
- `MessagingExtension`، `EventBusExtension` و `AddServiceEventAuth` در composition root ثبت شدند؛ با `EventBus:Enabled=false` رفتار runtime non-blocking باقی می‌ماند.
- cleanup دوره‌ای `DidarSyncRetentionCleanupHostedService` برای history/outbox/webhook اضافه شد.
- تنظیمات `DidarSync:Startup`، `DidarSync:Cleanup`، `Jwt`، `Messaging` و کلیدهای تکمیلی `ServiceAuth` اضافه شدند.
- logging ساخت‌یافته startup و cleanup اضافه شد؛ metric exporter اختصاصی هنوز اضافه نشده است.

### Spec Update

- `overview.fa.md`: رفتار runtime فاز ۹.
- `contracts.fa.md`: contract امنیت، startup، ServiceAuth/EventBus و cleanup.
- `acceptance.fa.md`: معیارهای runtime hardening.
- `changelog.fa.md`: ثبت تکمیل فاز.

### Done

- سرویس قبل از آماده شدن دیتابیس ادامه startup نمی‌دهد.
- endpointهای عملیاتی write فقط scope نوشتن و endpoint لیست outbox scope خواندن/نوشتن را قبول می‌کنند.
- upstream داخلی سپیدار از ServiceAuth استفاده می‌کند.
- cleanup داده‌های قدیمی طبق retention قابل تنظیم اجرا می‌شود.
- verification اجرایی build به درخواست کاربر انجام نشد.

## Phase 10 - End-To-End Integration

Status: Not Completed - blocked by live Didar sandbox/API key and final Sepidar environment verification

### Goal

تثبیت contract واقعی Sepidar و Didar، اجرای سناریوهای end-to-end و آماده‌سازی rollout.

### Deliverables

- تست E2E یا smoke script برای product sync کامل سپیدار به دیدار.
- تست E2E یا smoke script برای order sync کامل دیدار به سپیدار.
- تست‌های unit حداقلی برای helper/parser/paging و product gateway دیدار اضافه شده‌اند و `DidarSyncService.Infrastructure.Didar.Tests` با ۱۱ تست pass شده است.
- اجرای live ابزار smoke دیدار با `DIDAR_API_BASE_URL` و `DIDAR_API_KEY` واقعی و ثبت responseهای sanitize شده برای مسیرهای محصول و deal search انجام شده؛ `deal-get` هنوز مانده است.
- نهایی کردن mapping fieldهای معامله/line/customer/address بر اساس نمونه‌های sandbox دیدار.
- اعتبارسنجی endpointها و payloadهای create quotation/customer سپیدار در محیط واقعی/تستی.
- مستندات config نهایی محیط‌ها شامل secret/envهای لازم، endpointها، status/markerهای دیدار و تنظیمات سپیدار.
- playbook rollout و rollback، شامل الزام غیرفعال بودن write path موازی integration رسمی دیدار-سپیدار.
- بازبینی retention، rate limit، batch size و policyهای retry بعد از smoke واقعی.

### Spec Update

- همه فایل‌های OpenSpect باید با رفتار واقعی نهایی همگام شوند.
- `changelog.fa.md`: نسخه آماده rollout.

### Done

- محصول سپیدار در دیدار create/update می‌شود و response sanitize شده آن در `docs/specs/integration-samples/` ثبت شده است.
- سفارش/معامله دیدار در سپیدار create می‌شود و response sanitize شده مسیر dispatch ثبت شده است.
- rerun سرویس duplicate محصول یا سفارش/فاکتور سپیدار نمی‌سازد.
- mapping قطعی دیدار و سپیدار در `contracts.fa.md` ثبت شده است.
- rollout/rollback قابل اجرا و وابستگی‌های محیطی مستند شده‌اند.

## Correction Roadmap - Didar API Alignment

بعد از بازبینی با مستندات عمومی دیدار، مشخص شد فازهای ۴ و ۵ روی چند فرض REST عمومی بنا شده‌اند که با contract مستندشده دیدار هم‌راستا نیستند. roadmap اصلاحی مستقل در فایل زیر ثبت شد:

- `docs/specs/phases/11-didar-api-alignment-roadmap.fa.md`

وضعیت فعلی correctionها:

- فاز ۱۱: پیاده‌سازی فنی و تست‌های unit کدنویسی شده‌اند، ولی mapping نهایی سفارش تا آماده شدن نمونه deal دارای داده قطعی نیست.
- فاز ۱۲: live smoke برای product search/categories/save و deal search انجام شده؛ `deal-get` هنوز انجام نشده است.

## Correction Phase 13 - صحت Sync و مهاجرت Runtime

Status: In Progress - Problem 01، Problem 02، Problem 04 و Problem 05 پیاده‌سازی شده‌اند؛ در Problem 03 wiring محلی، provisioning/read-back providerها و افزایش نسخه سرویس/env انجام شده و sign-off نهایی migration runtime هنوز به evidence سرویس deployed، discovery و health وابسته است.

OpenSpec اصلاحی در فایل زیر ثبت شد:

- `docs/specs/phases/13-sync-correctness-and-runtime-migration.fa.md`

تمرکز فعلی:

- ایمنی cursor با محدود کردن fetch سفارش جدید به ظرفیت قابل پردازش باقی‌مانده پیاده شده است.
- initial product sync و scheduled snapshot دیدار مطابق الگوی `WooSyncService` پیاده شده‌اند.
- کار پیاده‌سازی Problem 03 با wiring اکستنشن `ServiceDiscoveryExtension`، انتقال/provision کردن config غیرحساس مصرف‌کننده discovery برای Identity/Sepidar زیر `ServiceDiscovery:Services`، حفظ fallbackهای سازگاری `IDENTITY_BASE_URL` و `SEPIDAR_BASE_URL`، verification خواندن Consul config و Vault secret با HTTP `200` و همگام‌سازی نسخه سرویس/env روی `0.1.8` انجام شده است.
- migration runtime تا verification مقدارهای merge شده در `IConfiguration` از داخل سرویس deployed، check گذرای Consul service discovery و موفقیت یک smoke endpoint وابسته به config/secret، کامل اعلام نمی‌شود.
- readiness filtering سفارش دیدار برای حالت status در production امن شده است؛ mapping نهایی stage/custom-marker واقعی هنوز به نمونه deal دارای داده وابسته است.
- failure semantics lookup مشتری در `OrderService` و dispatcher مستقیم سپیدار دیدار پیاده شده است؛ lookup miss می‌تواند customer create کند ولی خطای provider/create مسیر سفارش را برای retry fail می‌کند.
