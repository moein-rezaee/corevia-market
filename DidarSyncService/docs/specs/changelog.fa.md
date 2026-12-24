[English](./changelog.md) | [فارسی](./changelog.fa.md)

# DidarSyncService Spec Changelog

## Unreleased (2026-09-22)

- `DidarSyncService` صراحتاً deprecated علامت‌گذاری شد: بنر برجسته‌ی deprecation به `README.md`/`.fa.md`، `AGENTS.md` و `docs/specs/README.md`/`.fa.md`/`overview.md`/`.fa.md` اضافه شد که میگه این سرویس با provider دیدار توی ریپوی `corevia-sync` جایگزین شده و در یک پاک‌سازی جداگانه‌ی بعدی از این مونوریپو حذف خواهد شد. هیچ سورس، اتصال `docker-compose`، یا ورودی کلاینت IdentityService دست‌نخورده نشد -- سرویس همچنان کاملاً فعال و کاربردی است.

## Unreleased (2026-06-04)

- رشد transaction log با retention بیست‌وچهارساعته، cleanup batch‌شده و recovery model نوع `SIMPLE` روی دیتابیس اختصاصی DidarSync محدود شد. نسخه به `0.1.27` رسید.
- پاک‌سازی batch‌شده snapshotهای غیرفعال محصول و projectionهای آن‌ها با حفظ snapshot فعال اضافه شد.

- replay مربوط به outbox محصول برای upsertهای failed دیدار اصلاح شد:
  - فیلد `Keywords` به criteria lookup محصول دیدار اضافه شد تا محصول موجود قبل از `product/save` پیدا شود و تلاش create با خطای duplicate-code مانع update نشود.
  - مسیر update محصول به `api/product/save/{id}` تغییر کرد و اگر config قدیمی هنوز `api/product/save` باشد، gateway segment شناسه را به endpoint اضافه می‌کند.
  - برای `Description` خالی/null fallback عنوان محصول اضافه شد تا ذخیره محصول دیدار description غیرخالی دریافت کند.
  - outbox محصول برای seed یا process کردن failed historyهای محصول دیگر منتظر marker تکمیل initial product sync نمی‌ماند.
  - وقتی lookup projection فعال محصولی برنگرداند، outbox ورودی محصول را از آخرین `ProductSyncHistory` ناموفق و request payload ذخیره‌شده بازسازی می‌کند و با `SyncSingleAsync` دوباره برای upsert در دیدار می‌فرستد.
  - outbox سفارش همچنان به readiness تکمیل initial product sync وابسته است.
  - پوشش regression اضافه شد تا ثابت کند replay محصول failed وقتی marker initial product sync ناقص است هم اجرا می‌شود.
  - دستور `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Tests/DidarSyncService.Infrastructure.Tests.csproj` با ۱۵ تست pass شد.
  - نسخه سرویس و env اصلی از `0.1.23` به `0.1.24` افزایش یافت.

- مالکیت checkpoint سفارش دیدار بعد از dispatch اصلاح شد:
  - readiness سینک سفارش از status معامله دیدار به فاکتورهای تاییدشده دیدار تغییر کرد؛ معامله اکنون فقط context منبع است و به‌تنهایی dispatch نمی‌شود.
  - `DidarApi:InvoiceSearchEndpoint`، `DidarApi:InvoiceGetEndpoint` و `DidarApi:ApprovedInvoiceStatuses` اضافه شدند.
  - پشتیبانی فاکتور accounting دیدار با `DidarApi:InvoiceListByDealEndpoint`، `DidarApi:InvoiceSellerInfoEndpoint`، parse کردن `InvoiceResponse` و status تاییدشده `Invoice` اضافه شد.
  - `DidarApi:AllowedOrderStatuses` منسوخ است و دیگر validation readiness در production را پاس نمی‌کند.
  - `DidarOrderSource` اکنون سندهای فاکتور را می‌خواند، statusهای فاکتور تاییدشده را فیلتر می‌کند، شناسه فاکتور را کلید idempotency می‌گذارد و شناسه معامله را فقط به‌عنوان context اختیاری نگه می‌دارد.
  - `CatalogOrderDispatcher` مقدار `BasketId` قطعی را از شناسه فاکتور دیدار می‌سازد.
  - `DidarOrderSource.FetchOrdersAsync` دیگر هنگام fetch مقدار `SyncCursor` را جلو نمی‌برد.
  - متد `IDidarOrderSource.AdvanceProcessedCursorAsync` اضافه شد و پیشروی checkpoint به `DidarOrderSyncOrchestrator` منتقل شد تا فقط بعد از رسیدن هر سفارش به `Success` یا `Skipped` انجام شود.
  - مقدار `ServiceAuth:Scope` به `catalog.read order.write` تغییر کرد و کلاینت Identity با شناسه `didarsync-service` هم‌راستا شد تا dispatch احرازشده به `OrderService` شرط policy `order.write` را پاس کند.
  - پوشش regression اضافه شد تا ثابت کند سفارش‌های failed بعد از dispatch cursor پایدار را جلو نمی‌برند و retryable می‌مانند.
  - دستور `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` با ۲۴ تست pass شد.
  - دستور `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Tests/DidarSyncService.Infrastructure.Tests.csproj --no-restore` با ۱۴ تست pass شد.
  - دستور `scripts/docs/audit.sh` در checkهای blocking pass شد و فقط warningهای section موجود را گزارش کرد.
  - نسخه سرویس و env اصلی از `0.1.18` به `0.1.23` افزایش یافت.

- بسته‌بندی Docker سرویس DidarSyncService با الگوی Nexus ریپو هم‌راستا شد:
  - imageهای پایه build و runtime به `${DOCKER_REGISTRY}/dotnet/*:9.0` با مقدار پیش‌فرض رجیستری داخلی Nexus یعنی `198.51.100.155:8084` تغییر کردند.
  - restore ابتدا `NuGet.config` را کپی می‌کند، source با build arg `NUGET_SOURCE` برای `NexusHosted` به‌روز می‌شود و restore با `--configfile ./NuGet.config` اجرا می‌شود.
  - build argهای `DOCKER_REGISTRY` و `NUGET_SOURCE` به Docker Compose اضافه شدند.
  - پورت runtime کانتینر، exposed port، نگاشت compose و healthcheck روی `5276` هم‌راستا شدند.
  - جستجوی deal دیدار اکنون `Criteria` خالی به provider می‌فرستد؛ statusهای readiness و فیلتر cursor بعد از پاسخ provider در خود سرویس اعمال می‌شوند تا خطای null-reference سمت دیدار ناشی از criteria پشتیبانی‌نشده، sync سفارش را block نکند.
  - parsing سفارش دیدار fieldهای case-insensitive/PascalCase برای deal، مشتری، آدرس و کد محصول nested را قبول می‌کند تا شکل‌های واقعی response دیدار بتوانند به `OrderService` dispatch شوند.
  - نسخه سرویس و env اصلی از `0.1.15` به `0.1.18` افزایش یافت.

- خطای write محصول دیدار و dispatch سفارش بعد از initial sync اصلاح شد:
  - metadata محلی از payloadهای save/update محصول دیدار حذف شد تا write فقط fieldهای رسمی `Product` تاییدشده با live smoke را بفرستد و HTTP `400` ناشی از شکل `Product.Fields` رخ ندهد.
  - مقدار `UnitPrice` محصول دیدار قبل از save/update به عدد صحیح JSON نرمال می‌شود تا قیمت‌های اعشاری `CatalogService` باعث validation و HTTP `400` دیدار نشوند.
  - request/response خطای write محصول دیدار در تاریخچه sync محصول ذخیره می‌شود تا retry failure قابل عیب‌یابی باشد.
  - lookup محصول دیدار سخت‌گیرانه شد و فقط match دقیق `Code`/`SKU`/`ProductCode` را update می‌کند تا نتیجه نامرتبط search دیدار با کد محصول دیگر update نشود.
  - gate بک‌گراند sync سفارش به جای صرفا snapshot فعال محصول، تکمیل history سینک اولیه محصول را لازم می‌داند.
  - وقتی واحد محصول source خالی باشد، fallback واحد پیش‌فرض دیدار ارسال می‌شود.
  - dispatch سفارش دیدار از مسیر HTTP احرازشده `OrderService` انجام می‌شود و `BasketId` قطعی از `DidarOrderId` ساخته می‌شود؛ DidarSyncService همچنان endpointهای مستقیم order/customer/quotation سپیدار را صدا نمی‌زند.
  - تنظیمات `DidarSync:OrderDispatch`، fallback `ORDER_BASE_URL` و `ServiceDiscovery:Services:Order` اضافه شد.
  - marker اولیه محصول سخت‌گیرانه شد: فقط آخرین batch اولیه با rowهای نهایی موفق/skip و بدون row failed/in-flight، order/outbox را آزاد می‌کند؛ startup initial sync در وجود failure محصول exception می‌دهد.
  - پوشش regression برای match دقیق lookup دیدار، payload محصول، نرمال‌سازی integer مقدار `UnitPrice`، fallback واحد، payload dispatch به `OrderService`، SKU خالی سفارش و failure در initial product sync اضافه شد.
  - نسخه سرویس و env اصلی از `0.1.11` به `0.1.15` افزایش یافت.

- مالکیت دسترسی DidarSyncService به سپیدار اصلاح شد:
  - مسیر مستقیم API/session/header سپیدار از DidarSyncService حذف شد.
  - `SepidarSync` برای خواندن محصول با `CatalogSync` و مسیر `CatalogService` جایگزین شد.
  - در `.env` واقعی سرویس، `SEPIDAR_BASE_URL` با `CATALOG_BASE_URL` جایگزین شد.
  - secretهای مستقیم سپیدار از contract runtime دیدار سینک حذف شدند؛ `LOGIN_USERNAME`، `LOGIN_PASSWORD` و `SEPIDAR_SERIAL` نباید برای DidarSyncService provision شوند.
  - dispatcher سفارش ثبت‌شده تا زمان وجود contract داخلی dispatch از مسیر `CatalogService` خطای صریح می‌دهد تا هیچ درخواست مستقیم سپیدار به‌اشتباه ارسال نشود.
  - scopeهای seed کلاینت M2M با شناسه `didarsync-service` به scopeهای عملیاتی DidarSync به‌همراه `catalog.read` تغییر کرد و scopeهای SepidarGateway حذف شدند.
  - کلیدهای واقعی Consul پاک‌سازی شدند: `sepidar-sync/*` و `sepidar/*` حذف، `catalog-sync/*` provision و `didar-sync/product-source-provider=CatalogService` تنظیم شد؛ read-back وجود کلیدهای جدید را تایید کرد.
  - مسیر secret واقعی Vault مربوط به DidarSync پاک‌سازی شد و کلیدهای مستقیم سپیدار/portal اتصال Didar-Sepidar حذف شدند؛ read-back بدون چاپ مقدار secret نبود این کلیدها را تایید کرد.
  - نسخه سرویس و env اصلی از `0.1.10` به `0.1.11` افزایش یافت.

- وابستگی runtime سرویس DidarSync به SepidarGateway حذف شد:
  - `SepidarSync` اکنون مستقیم به base URL خود API سپیدار وصل می‌شود و headerهای session سپیدار داخل خود DidarSyncService تزریق می‌شوند.
  - مدیریت register/login مستقیم سپیدار با `SepidarExtension` اضافه شد؛ فراخوانی‌های سپیدار دیگر از `ServiceDiscovery:Services:Sepidar` یا `ServiceAuth` داخلی استفاده نمی‌کنند.
  - parsing snapshot محصول، پاسخ آرایه‌ای مستقیم سپیدار را snapshot کامل تک‌صفحه‌ای می‌داند تا pagination تکراری full-list رخ ندهد.
  - lookup محصول با code/SKU وقتی endpoint اختصاصی `{code}` وجود ندارد، می‌تواند لیست مستقیم `api/Items` را بخواند و با code match کند.
  - پوشش `SepidarProductSourceTests` برای parsing آرایه مستقیم و lookup SKU بدون route gateway اضافه شد.
  - نسخه سرویس و env اصلی از `0.1.9` به `0.1.10` افزایش یافت.
  - اجرای runtime تا provision شدن secretهای مستقیم سپیدار یعنی `LOGIN_USERNAME`، `LOGIN_PASSWORD` و `SEPIDAR_SERIAL` در مسیر secret سرویس DidarSync blocked است.

- parsing snapshot محصول سپیدار و هم‌راستایی endpoint runtime اصلاح شد:
  - `SepidarProductSource` پاسخ‌های JSON آرایه‌ای را قبل از خواندن propertyهای envelope شیء قبول کرد.
  - پوشش تست `SepidarProductSourceTests` برای پاسخ آرایه‌ای اضافه شد.
  - کلیدهای runtime در Consul برای مقدار production یعنی `DidarApi:AllowedOrderStatuses[0]=Won`، sync اولیه خودکار محصول، sync سفارش، outbox، cleanup و base URL عملیاتی Sepidar provision شدند.
  - runtime داکر دوباره build/restart شد و health سرویس passing است، اما sync اولیه محصول همچنان به mapping موفق payload پایین‌دستی سپیدار/دیدار وابسته است.
  - نسخه سرویس و env اصلی از `0.1.8` به `0.1.9` افزایش یافت.

- verification محلی فاز اصلاحی ۱۳ دوباره اجرا شد:
  - `DidarSyncService.Infrastructure.Didar.Tests` با ۱۷ تست pass شد.
  - `DidarSyncService.Infrastructure.Tests` با ۱۰ تست pass شد.
  - `OrderService.Infrastructure.Tests` برای رفتار مرتبط customer resolver با ۲ تست pass شد.
  - build سرویس‌های `DidarSyncService.Api` و `OrderService.Api` با یک warning قدیمی deprecation در shared Logging pass شد.
  - `scripts/docs/audit.sh` از نظر blocking checks pass شد؛ warningهای section موجود خارج از phase docهای DidarSyncService باقی مانده‌اند.
  - migration runtime تا زمان تولید evidence عینی از discovery/health سرویس deployed و یک smoke endpoint وابسته به config/secret همچنان blocked است.

- failure semantics lookup مشتری در Problem 05 فاز اصلاحی ۱۳ پیاده شد:
  - `OrderService.HttpCustomerResolver` اکنون `404` را lookup miss می‌داند ولی برای خطاهای provider در CustomerService و response نامعتبر customer-create، `CustomerResolutionException` throw می‌کند.
  - dispatch مستقیم سپیدار در دیدار اکنون lookup `404` را miss می‌داند ولی روی خطای non-success lookup/create exception می‌دهد تا attempt سفارش دیدار retryable بماند و customer duplicate ساخته نشود.
  - پوشش `OrderService.Infrastructure.Tests` برای تفاوت provider failure و lookup miss در customer create اضافه شد.
  - پوشش `DidarSyncService.Infrastructure.Tests` اضافه شد تا ثابت کند transient customer lookup failure، customer create یا order create را صدا نمی‌زند.
  - نسخه سرویس و env اصلی از `0.1.7` به `0.1.8` افزایش یافت.

- ایمنی status readiness در Problem 04 فاز اصلاحی ۱۳ پیاده شد:
  - `DidarApi:AllowAllOrderStatuses` به عنوان switch صریح تست غیر production اضافه شد.
  - validation تنظیمات production اکنون وقتی `AllowedOrderStatuses` خالی باشد یا حالت allow-all فعال باشد fail-fast می‌شود.
  - source سفارش دیدار وقتی readiness filter تنظیم نشده باشد خروجی خالی می‌دهد و `SyncCursor` را جلو نمی‌برد.
  - تست برای غیرفعال‌سازی بدون filter، رفتار allow-all صریح، و failureهای validation production اضافه شد.
  - نسخه سرویس و env اصلی از `0.1.6` به `0.1.7` افزایش یافت.

- کار پیاده‌سازی/مستندسازی قابل انجام Problem 03 فاز اصلاحی ۱۳ قبل از sign-off سرویس deployed کامل شد:
  - `ServiceDiscoveryExtension` در composition root سرویس DidarSync ثبت شد.
  - config مصرف‌کننده discovery-first برای Identity و Sepidar زیر `ServiceDiscovery:Services` اضافه شد و fallbackهای سازگاری `IDENTITY_BASE_URL` و `SEPIDAR_BASE_URL` حفظ شدند.
  - کلیدهای غیرحساس ServiceDiscovery consumer زیر prefix فعال Consul provision شدند.
  - نام‌های target مربوط به production از `appsettings.json` محلی حذف شدند و نام‌های production از Consul تأمین می‌شوند.
  - خواندن Consul config و Vault secret با HTTP `200` verify شد؛ discovery مربوط به DidarSyncService هنوز هیچ check برنگرداند، بنابراین sign-off کامل migration runtime همچنان blocked/incomplete است.
  - نسخه سرویس و env اصلی از `0.1.5` به `0.1.6` افزایش یافت.

- automation محصول در Problem 02 فاز اصلاحی ۱۳ پیاده شد:
  - `IProductSnapshotSyncRunner` اضافه شد تا snapshot سپیدار را بسازد و snapshot فعال را به دیدار sync کند.
  - `DidarInitialProductSyncJob` با gate `DidarSync:Jobs:EnableInitialProductSyncOnStartup` و marker پایدار initial در `ProductSyncHistory` اضافه شد.
  - `DidarProductSnapshotDailyHostedService` با gateهای `EnableProductSnapshotSchedule`، `ProductSnapshotRunAtLocalTime` و `ProductSnapshotScheduleTimeZoneId` اضافه شد.
  - `HasCompletedInitialSyncAsync` اکنون rowهای initial با statusهای `Created`، `Updated` یا `Skipped` را marker کامل پایدار می‌داند.
  - پوشش `DidarSyncService.Infrastructure.Tests` برای gateهای startup initial sync، skip بر اساس marker پایدار، gate غیرفعال بودن Sepidar، اعتبارسنجی schedule نامعتبر، و اجرای runner زمان‌بندی‌شده روزانه اضافه شد.
  - `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Tests/DidarSyncService.Infrastructure.Tests.csproj --verbosity minimal /nr:false` با ۸ تست pass شد.
  - نسخه سرویس و env اصلی از `0.1.3` به `0.1.4` افزایش یافت.

- ایمنی cursor در Problem 01 فاز اصلاحی ۱۳ پیاده شد:
  - `IDidarOrderSource.FetchOrdersAsync` ظرفیت باقی‌مانده سفارش جدید را می‌پذیرد و قبل از جلو بردن cursor، `Limit` صفحه دیدار را محدود می‌کند.
  - `DidarOrderSyncOrchestrator.SyncPendingOrdersAsync` ابتدا retry orderها را fetch می‌کند و سفارش جدید را فقط برای ظرفیت باقی‌مانده `MaxOrdersPerRun` می‌خواند.
  - پوشش unit اضافه شد تا ثابت کند cursor فقط تا subset قابل پردازش برگشتی جلو می‌رود.
  - `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` با ۱۲ تست pass شد.
  - نسخه سرویس و env اصلی از `0.1.2` به `0.1.3` افزایش یافت.

- README سرویس و OpenSpecهای اصلی با فاز اصلاحی ۱۳ هم‌راستا شدند:
  - README اکنون به فاز ۱۳ لینک می‌دهد و evidence مهاجرت runtime را قبل از cleanup/تکمیل الزامی می‌داند.
  - `overview.fa.md`، `contracts.fa.md` و `acceptance.fa.md` رفتار پیاده‌شده ایمنی cursor بر اساس ظرفیت باقی‌مانده قابل پردازش، jobهای automation محصول، evidence read-back مربوط به Problem 03 و blockerهای باقی‌مانده sign-off runtime را ثبت کردند.
  - هم‌سطحی job محصول startup/schedule، readiness filter production، evidence مهاجرت runtime و تفکیک lookup miss مشتری از خطای provider وارد specهای اصلی سرویس شد.

- OpenSpec اصلاحی فاز ۱۳ اضافه شد:
  - gap مربوط به cursor سفارش دیدار مستند شد؛ سفارش‌های fetch شده ولی پردازش‌نشده ممکن است skip شوند.
  - اضافه شدن initial product sync و scheduled snapshot برای دیدار مطابق الگوی WooSyncService الزامی شد.
  - evidence لازم برای مهاجرت Consul/Vault و cleanup فایل‌های local قبل از اعلام تکمیل runtime migration تعریف شد.
  - فیلتر production-safe برای status/stage/marker سفارش دیدار الزامی شد.
  - اثر مشکل failure semantics lookup مشتری روی WooSync از مسیر OrderService تأیید شد و محل اصلاح مشترک OrderService تعیین شد.
  - روشن شد که lookup miss مشتری نباید failure نهایی create-order باشد: OrderService باید در صورت وجود اطلاعات کافی مشتری را بسازد، ولی خطاهای واقعی provider/processing باید fail شوند تا outbox retry کند.

- مرحله باز محلی Correction Phase 11 تکمیل شد:
  - `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` با موفقیت اجرا شد.
  - نتیجه تست‌ها: ۱۱ pass، ۰ fail، ۰ skip.
  - وضعیت roadmap فاز ۱۱ از بلاک بودن اجرای test runner به `Implemented and Unit-Verified` تغییر کرد.
  - فاز ۱۰ همچنان برای sample زنده `deal-get` دارای داده، mapping نهایی سفارش/مشتری/آدرس/line و verification سپیدار کامل نشده است.

- فایل `DidarSyncService/docker-compose.yml` مشابه الگوی WooSyncService اضافه شد:
  - image با `DIDARSYNC_APP_VERSION` ساخته می‌شود و fallback نسخه به `0.1.2` افزایش یافت.
  - سرویس با env/appsettings bind mount، شبکه‌های `services`، `data` و `messaging`، healthcheck روی `http://localhost:8080/health` و پورت میزبان `5276` تعریف شد.
  - Dockerfile سرویس `ASPNETCORE_URLS=http://+:8080` را برای runtime کانتینر ثبت می‌کند؛ healthcheck با probe مبتنی بر bash TCP انجام می‌شود تا تصویر runtime به نصب apt/curl وابسته نباشد.

- verification اجرای Docker برای DidarSyncService اصلاح شد:
  - ProjectReferenceهای shared جاافتاده به لایه restore در Dockerfile اضافه شدند تا build کانتینر `DataSyncExtension`، `EventBus`، `JwtSecurityExtension`، `MessagingProvider`، `ServiceAuthExtension`، `ServiceDiscoveryExtension`، `BusinessId` و `ProviderPolicy` را کامل restore کند.
  - factory طراحی `DidarSyncDbContext` و migration بدون عملیات برای snapshot runtime اضافه شد تا EF Core مدل فعلی را هنگام startup migration به عنوان pending تشخیص ندهد.
  - Docker build موفق شد، سرویس با Docker Compose بالا آمد، migrationهای دیتابیس با موفقیت اعمال شدند و `/v1/api/health` پاسخ HTTP 200 برگشت.
  - `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` با ۱۱ تست pass شد.
- Correction Phase 12 live smoke محصول تکمیل شد:
  - `product-search` و `deal-search` با API key واقعی دیدار و auth query string `apikey` اجرا شدند و هر دو HTTP 200 برگشتند.
  - `api/product/categories` اجرا شد و category معتبر production برای write smoke دریافت شد.
  - `product-save` با wrapper رسمی `Product`، `ProductCategoryId` معتبر و کد تستی `COREVIA-SMOKE-*` اجرا شد و HTTP 200 برگشت.
  - `product-search` بعد از write محصول ساخته‌شده را در `Response` آرایه‌ای برگرداند.
  - خروجی‌های sanitize شده request/response/summary در `docs/specs/integration-samples/` ثبت شد.
  - نمونه live محصول `Response` آرایه‌ای و نمونه live معامله `Response.TotalCount` و `Response.List` خالی داشت؛ contract و acceptance مطابق همین نمونه‌ها اصلاح شدند.
  - `DidarApiEnvelopeParser` با تست جدید `Response` آرایه‌ای پوشش داده شد.
  - `DidarProductGateway` criteria محصول را با کلیدهای قطعی `Code`، `SKU` و `ProductCode` به صورت PascalCase ارسال می‌کند تا serializer آن‌ها را camelCase نکند.
  - `DidarProductGateway` create/update را به payload رسمی `Product`، `ProductCategoryId`، `Unit` و `UnitPrice` منتقل کرد و metadata داخلی را در `Product.Fields` نگه می‌دارد.
  - تنظیمات `DidarApi:ProductCategoriesEndpoint` و `DidarApi:DefaultProductCategoryId` به appsettings و Consul اضافه و read-back شدند.
  - نسخه سرویس و env اصلی از `0.1.0` به `0.1.1` افزایش یافت.
  - `deal-get` به نبود `DIDAR_SMOKE_DEAL_ID` skip شد.
  - runner .NET در محیط محلی با خطای `System.Net.CookieContainer` قبل از ارسال request شکست خورد؛ verification با curl و فایل config موقت اجرا شد و فایل‌های موقت حاوی credential پاک شدند.
- پوشش unit مسیر manual/retry سفارش دیدار تکمیل‌تر شد:
  - `DidarOrderSource.FetchOrdersByIdsAsync` برای `deal-get` با idهای distinct، عبور از `404`، فیلتر status، ارسال `apikey` در query string، mapping حداقلی customer/address/line و جلو نبردن cursor پوشش داده شد.
  - پروژه اصلی `DidarSyncService.Infrastructure.Didar` با `dotnet build --no-restore` موفق build شد.
  - build پروژه تست همچنان به دلیل resolve نشدن `Microsoft.NET.Test.Sdk`، `xunit` و `xunit.runner.visualstudio` با `PackageSourceMapping` کامل نشد.
- تست‌های unit مسیر محصول Didar API alignment اضافه شد:
  - `DidarProductGateway` برای lookup محصول با `ProductSearchEndpoint`، payload `From`/`Limit`/`Criteria` و query string `apikey` پوشش داده شد.
  - حالت response بدون product id در lookup، مسیر create با payload محافظه‌کارانه save و مسیر update با route/payload دارای product id پوشش داده شد.
  - پروژه اصلی `DidarSyncService.Infrastructure.Didar` با `dotnet build --no-restore` موفق build شد.
  - اجرای build/test پروژه تست همچنان به دلیل نبود پکیج‌های `Microsoft.NET.Test.Sdk`، `xunit` و `xunit.runner.visualstudio` در `NexusHosted` کامل نشد؛ تلاش با NuGet.org هم به دلیل فعال بودن `PackageSourceMapping` برای این source مجاز نبود.
- تست‌های unit حداقلی Correction Phase 11 برای Didar API alignment اضافه شد:
  - `DidarApiRequestBuilder` برای افزودن `apikey` به query string و ساخت payload search با نام فیلدهای تنظیم‌پذیر پوشش داده شد.
  - `DidarApiEnvelopeParser` برای خواندن `Response.List`/`Response.TotalCount` و fallbackهای lowercase/items پوشش داده شد.
  - `DidarOrderSource` با fake `HttpClient` برای paging با `From`/`Limit`/`TotalCount`، فیلتر status و پیشروی cursor پوشش داده شد.
  - پروژه اصلی `DidarSyncService.Infrastructure.Didar` با موفقیت build شد.
  - اجرای `dotnet test` برای پروژه تست به دلیل نبود پکیج‌های `Microsoft.NET.Test.Sdk`، `xunit` و `xunit.runner.visualstudio` در source داخلی Nexus کامل نشد.
- کانفیگ runtime غیرحساس DidarSyncService در Consul زیر `nikplus/prd/didarsync-service` با مقدارهای فعلی `appsettings.json` provision شد.
- سکرت‌های runtime DidarSyncService در Vault زیر `nikplus/sync/prd/didarsync-service` ساخته شد و bootstrap `.env` سرویس به همین مسیر production همگام شد.
- کلاینت M2M مربوط به `didarsync-service` برای Identity در Consul/Vault ثبت شد تا `ServiceAuthExtension` سرویس با secret معتبر بالا بیاید.
- وضعیت فازهای DidarSyncService بازبینی و مستندات اصلاح شد:
  - فازهای ۰۱ تا ۰۹ همچنان پیاده‌سازی‌شده محسوب می‌شوند، با بدهی مشخص تست خودکار و verification اجرایی در چند فاز.
  - فاز ۱۰ به عنوان `Not Completed` ثبت شد و وابستگی آن به sandbox/API key واقعی دیدار و verification سپیدار صریح شد.
  - Correction Phase 11 از `Completed` به `Implemented; verification and final field mapping pending` اصلاح شد تا ادعای mapping قطعی fieldهای دیدار قبل از sandbox حذف شود.
  - Correction Phase 12 به عنوان preflight-only ثبت شد؛ اجرای live و responseهای واقعی هنوز وجود ندارند.
  - کارهای باقی‌مانده برای product payload، deal/order mapping، status/marker واقعی دیدار، تست‌های unit helper/parser و smoke end-to-end به roadmap اضافه شد.
- Correction Phase 12 preflight اجرا شد:
  - `DidarSyncService.Tools.DidarSmoke` با موفقیت build شد.
  - runner در محیط فعلی بدون `DIDAR_API_BASE_URL` و `DIDAR_API_KEY` اجرا شد و مطابق contract با exit code `2` متوقف شد.
  - summary sanitize شده preflight در `docs/specs/integration-samples/didar-smoke-summary.sanitized.json` ثبت شد.
  - اجرای live product/deal smoke همچنان منتظر API key و sandbox واقعی دیدار است.
- Correction Phase 12 sandbox verification آماده اجرا شد:
  - پروژه `DidarSyncService.Tools.DidarSmoke` برای اجرای smoke مستقل دیدار اضافه شد.
  - smokeهای read-only محصول و معامله با `From`/`Limit`/`Criteria` و auth query string `apikey` آماده شدند.
  - smoke اختیاری `deal-get` با `DIDAR_SMOKE_DEAL_ID` و smoke کنترل‌شده `product-save` با `DIDAR_SMOKE_ENABLE_WRITE=true` اضافه شد.
  - خروجی‌های request/response/summary به صورت sanitize شده در `docs/specs/integration-samples/` ذخیره می‌شوند.
  - runner در نبود تنظیمات الزامی یا خطاهای HTTP/network summary قابل بررسی تولید می‌کند و query string/secret را از endpoint، raw body و messageهای خطا حذف می‌کند.
  - اجرای زنده به دلیل نبود API key/محیط sandbox در workspace انجام نشد.
- Correction Phase 11 Didar API contract alignment پیاده‌سازی شد:
  - تنظیمات `DidarApi` از auth/header و endpointهای فرضی `orders/products` به `apikey` query، product search/save و deal search/get تغییر کرد.
  - helper مشترک `DidarApiRequestBuilder` برای ساخت requestهای JSON و افزودن `apikey` به query string اضافه شد.
  - helper مشترک `DidarApiEnvelopeParser` برای خواندن `Response`، `Response.List` و `Response.TotalCount` اضافه شد.
  - lookup محصول دیدار از search با `From`/`Limit`/`Criteria` استفاده می‌کند و create/update از save endpoint تنظیم‌پذیر می‌رود.
  - source سفارش دیدار از GET page/pageSize به POST deal search با `From`/`Limit` و توقف بر اساس `TotalCount` تغییر کرد.
  - mapping دقیق fieldهای محصول/معامله همچنان باید در فاز sandbox verification با نمونه response واقعی sanitize شده نهایی شود.
- نقش معماری سرویس قطعی شد: `DidarSyncService` جایگزین کامل integration رسمی دیدار-سپیدار است، نه مکمل آن.
- بازبینی alignment با مستندات عمومی دیدار انجام شد و roadmap اصلاحی `11-didar-api-alignment-roadmap.fa.md` اضافه شد.
- Phase 09 runtime hardening تکمیل شد:
  - startup initializer دیتابیس اضافه شد و startup تا آماده شدن DB با retry ادامه نمی‌دهد.
  - `JwtSecurityExtension`، policyهای `DidarSyncRead`/`DidarSyncWrite` و تفکیک دسترسی endpointهای read/write اضافه شدند.
  - `ServiceAuthExtension` برای HttpClient داخلی سپیدار فعال شد.
  - `MessagingExtension`، `EventBusExtension` و bridge احراز هویت event در composition root ثبت شدند.
  - cleanup دوره‌ای retention برای product/order/webhook history و outbox موفق اضافه شد.
  - تنظیمات `DidarSync:Startup`، `DidarSync:Cleanup`، `Jwt`، `Messaging` و کلیدهای تکمیلی `ServiceAuth` اضافه شدند.
  - build به درخواست کاربر اجرا/تکمیل نشد.
- Phase 08 outbox and webhook/event fallback تکمیل شد:
  - `ISyncOutboxRepository` برای list و retry دستی کامل شد.
  - `SyncOutboxRepository` قابلیت `GetPageAsync` و `RetryAsync` گرفت.
  - `DidarSyncOutboxHostedService` اضافه شد و due itemها را با lock، backoff نمایی و jitter پردازش می‌کند.
  - retry محصول از آخرین `ProductSyncHistory`های `Failed` تا سقف `DidarSync:ProductSync:RetryCount` seed می‌شود.
  - retry سفارش از `OrderSyncHistory`های retryable تا سقف `DidarSync:OrderSync:RetryCount` seed می‌شود، اما وقتی `DidarOrderSyncJob` فعال باشد outbox سفارش idle می‌ماند.
  - product/order outbox تا تکمیل initial product sync marker مبتنی بر history defer می‌شود.
  - endpointهای `GET /v1/api/outbox` و `POST /v1/api/outbox/{id}/retry` اضافه شدند.
  - webhook/event inbound controller اضافه نشد چون contract قطعی دیدار/سپیدار برای این فاز وجود ندارد.
  - build به درخواست کاربر اجرا/تکمیل نشد.
- Phase 07 continuous order sync job تکمیل شد:
  - contract `IDidarOrderSyncOrchestrator` اضافه شد.
  - `DidarOrderSyncOrchestrator` برای ترکیب سفارش‌های جدید دیدار با retry candidates و dispatch به سپیدار اضافه شد.
  - جلوگیری از ایجاد duplicate سفارش موفق با بررسی history و constraint موجود انجام شد.
  - ثبت history نهایی برای `Success`، `Skipped`، `NotMapped` و `Failed` اضافه شد.
  - `DidarOrderSyncJob` با `DataSyncExtension` و نام `DidarOrderSync` اضافه شد.
  - gate سفارش بر اساس snapshot فعال محصول و تنظیم `DidarSync:OrderSync:RequireActiveProductSnapshot` اضافه شد.
  - endpointهای `POST /v1/api/orders/sync/run` و `POST /v1/api/orders/sync/{didarOrderId}` اضافه شدند.
  - تنظیمات `DidarSync:OrderSync` و `DataSync:Jobs:DidarOrderSync` اضافه شد.
  - build به درخواست کاربر اجرا/تکمیل نشد.
- Phase 06 Sepidar order dispatcher تکمیل شد:
  - contract `ISepidarOrderDispatcher` اضافه شد.
  - مدل خروجی `SepidarOrderDispatchResult` و exception نگاشت `SepidarOrderDispatchMappingException` اضافه شد.
  - dispatcher سفارش سپیدار در `Infrastructure.Sepidar` اضافه و در DI ثبت شد.
  - resolve مشتری بر اساس phone/email، ساخت مشتری جدید و fallback تنظیم‌پذیر `DefaultCustomerId` اضافه شد.
  - resolve آیتم‌های سفارش بر اساس SKU و `ISepidarProductSource.FetchProductByCodeAsync` اضافه شد.
  - payload ساخت quotation سپیدار با GUID پایدار بر اساس `DidarOrderId`، currency/saleType/stock تنظیم‌پذیر و آیتم‌های resolve شده ساخته می‌شود.
  - تنظیمات endpoint و policy سفارش در `SepidarSync` اضافه شد.
  - build به درخواست کاربر اجرا/تکمیل نشد.
- Phase 05 Didar order source تکمیل شد:
  - مدل core مستقل از پروایدر `DidarOrderSyncInput` به همراه customer/address/line اضافه شد.
  - contract `IDidarOrderSource` اضافه شد.
  - DTO و mapper سفارشات دیدار در `Infrastructure.Didar` اضافه شد.
  - source صفحه‌ای دیدار برای سفارشات جدید بعد از cursor اضافه شد.
  - cursor خواندن سفارشات با `SyncCursor` و نام تنظیم‌پذیر `DidarApi:OrderCursorName` اضافه شد.
  - فیلتر statusهای مجاز با `DidarApi:AllowedOrderStatuses` اضافه شد.
  - fetch سفارش با id برای retry/manual مسیرهای آینده آماده شد.
  - تنظیمات endpoint و query سفارش دیدار در `DidarApi` اضافه شد.
  - build به درخواست کاربر اجرا/تکمیل نشد.
- Phase 04 Didar product gateway and normal product sync تکمیل شد:
  - contractهای `IDidarProductGateway` و `IDidarProductSyncOrchestrator` اضافه شدند.
  - gateway HTTP دیدار با auth، retry و rate-limit تنظیم‌پذیر اضافه شد.
  - orchestrator محصول برای sync نوع `Normal` از projection فعال اضافه شد.
  - lookup بر اساس code/SKU قبل از create/update انجام می‌شود تا اجرای مجدد duplicate نسازد.
  - ثبت `ProductSyncHistory` برای `Created`، `Updated`، `Skipped` و `Failed` اضافه شد.
  - endpointهای `POST /v1/api/products/sync/run` و `POST /v1/api/products/sync/{code}` اضافه شدند.
  - تنظیمات endpoint template دیدار در `DidarApi` اضافه شد.
  - build به درخواست کاربر اجرا/تکمیل نشد.
- Phase 03 Sepidar product source and snapshot تکمیل شد:
  - مدل core مستقل از پروایدر `DidarProductSyncInput` اضافه شد.
  - contractهای `ISepidarProductSource` و `IProductSnapshotBuilder` اضافه شدند.
  - DTO و mapper محصولات سپیدار در `Infrastructure.Sepidar` اضافه شد.
  - source صفحه‌ای سپیدار برای full snapshot، batch و fetch تک‌محصول اضافه شد.
  - `ProductSnapshotBuilder` اضافه شد و snapshot موفق را فعال، snapshot قبلی را archive و projection قبلی را soft-delete می‌کند.
  - duplicate code در source سپیدار snapshot را failed می‌کند.
  - endpoint دستی `POST /v1/api/products/sync/snapshot` اضافه شد.
  - تنظیمات `SepidarSync:ProductEndpoint` و `SepidarSync:ProductByCodeEndpointTemplate` اضافه شد.
  - build به درخواست کاربر اجرا/تکمیل نشد.
- Phase 02 domain and persistence تکمیل شد:
  - entityهای `ProductSnapshot`، `ProductProjection`، `ProductSyncHistory`، `OrderSyncHistory`، `WebhookHistory`، `SyncOutbox` و `SyncCursor` اضافه شدند.
  - enumهای وضعیت snapshot، محصول، سفارش، webhook و outbox اضافه شدند.
  - repository portهای core در Domain و پیاده‌سازی EF آنها در Infrastructure اضافه شدند.
  - `DidarSyncDbContext` با schema `didar` و constraintهای idempotency اضافه شد.
  - migration اولیه `20260528000001_InitialDidarPersistence` اضافه شد.
  - DI عمومی سرویس برای DbContext و repositoryها بروزرسانی شد.
  - اجرای build/restore به درخواست کاربر ادامه داده نشد.
- Phase 01 scaffold تکمیل شد:
  - پروژه‌های `Api`، `Application`، `Domain`، `Infrastructure`، `Infrastructure.Sepidar` و `Infrastructure.Didar` ایجاد و به `Corevia.sln` اضافه شدند.
  - composition root اولیه با logging، swagger، auth policy placeholder و DI پایه اضافه شد.
  - endpoint سلامت `GET /v1/api/health` اضافه شد.
  - `appsettings.json` با گروه‌های `DidarSync`، `DidarSyncDb`، `SepidarSync`، `DidarApi`، `ServiceAuth` و `EventBus` اضافه شد.
  - `Dockerfile` و فایل HTTP پایه اضافه شدند.
  - build فاز scaffold با موفقیت بررسی شد.
- baseline OpenSpect سرویس `DidarSyncService` اضافه شد.
- scope سرویس مشخص شد: محصولات از سپیدار به دیدار و سفارشات از دیدار به سپیدار.
- معماری مرحله‌ای مشابه `WooSyncService` تعریف شد.
- تفاوت اصلی نسبت به WooSync ثبت شد: سینک محصول فقط `Normal` است و منطق attribute-based وجود ندارد.
- فازهای پیاده‌سازی مستقل برای scaffold، persistence، product snapshot، product sync، order sync، outbox، runtime hardening و integration نهایی تعریف شد.
[English](./changelog.md)

## نسخه در دست انتشار

- راه‌اندازی DidarSync با SQL Server اکنون ابتدا به دیتابیس `master` متصل می‌شود،
  در صورت نبودن `SQLSERVER_DB` آن را می‌سازد و سپس تنظیم recovery و migrationهای
  EF را اجرا می‌کند. این رفتار با WooSync همسان شد و خطای SQL 4060 برای دیتابیس
  provision نشده‌ای مانند `didarsyncdb` دیگر باعث توقف سرویس نمی‌شود.

## 0.1.26 (2026-06-18)

- Windows Service host lifetime اضافه شد تا فایل اجرایی نصب‌شده توسط bootstrap، handshake راه‌اندازی SCM را کامل کند.
- اولویت configuration متمرکز اصلاح شد تا `ORDER_BASE_URL` خوانده‌شده از Vault مقدار fallback داخل پکیج را override کند.
- نسخه `DidarSyncService.Api.csproj` و `DIDARSYNC_APP_VERSION` روی `0.1.26` همگام شد.
