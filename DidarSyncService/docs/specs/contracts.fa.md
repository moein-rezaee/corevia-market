[English](./contracts.md) | [فارسی](./contracts.fa.md)

# DidarSyncService Contracts Spec

## Current Contract Status - 2026-05-31

- قراردادهای داخلی core، persistence، orchestrator، outbox و runtime برای فازهای ۰۱ تا ۰۹ پیاده‌سازی شده‌اند.
- قرارداد Didar API از نظر auth query string، envelope و paging اصلاح شده است.
- قرارداد دقیق fieldهای دیدار هنوز نهایی نیست و باید بعد از اجرای sandbox در همین فایل تثبیت شود.
- فاز ۱۰ end-to-end هنوز contract آماده rollout تولید نکرده است.
- فاز اصلاحی ۱۳ باز است؛ contractهای cursor، job محصول، readiness filter، مهاجرت runtime و failure lookup مشتری که در ادامه آمده‌اند target اصلاح هستند و تا وقتی تست و evidence runtime ندارند نباید fully implemented فرض شوند.

## Provider/Core Contract

- Application و Domain نباید DTO اختصاصی Sepidar یا Didar را ببینند.
- source سپیدار محصولات را به `DidarProductSyncInput` نگاشت می‌کند.
- source دیدار سفارشات را به `DidarOrderSyncInput` نگاشت می‌کند.
- dispatcher دیدار فقط مسئول create/update محصول در دیدار است.
- dispatcher سپیدار فقط مسئول create order/invoice در سپیدار است.
- انتخاب providerها از تنظیمات انجام می‌شود، اما نسخه اول فقط `Sepidar` برای source سفارش مقصد و `Didar` برای CRM مقصد را پشتیبانی می‌کند.
- `DidarSyncService` جایگزین کامل integration رسمی دیدار-سپیدار برای دامنه داده پیکربندی‌شده است، نه مکمل آن.
- هیچ سرویس/اتصال دیگری نباید برای همان سفارش‌های دیدار، سفارش/فاکتور سپیدار بسازد؛ در غیر این صورت idempotency این سرویس نمی‌تواند جلوی duplicate بیرونی را بگیرد.
- API دیدار فقط source سفارش/معامله و destination محصول است؛ API سپیدار source محصول و destination سفارش/فاکتور است.
- اگر integration رسمی دیدار-سپیدار در tenant فعال باشد، باید write pathهای هم‌پوشان آن قبل از فعال کردن این سرویس غیرفعال یا با marker/دامنه داده جدا شوند.

## Phase 03 Sepidar Product Source Contract

- `ISepidarProductSource` تنها contract دریافت محصول از سپیدار برای core است.
- متد `FetchAllProductsForSnapshotAsync(pageSize, cancellationToken)` همه صفحات محصول را با sort بر اساس code دریافت می‌کند.
- متد `FetchProductBatchAsync(pageNumber, pageSize, cancellationToken)` یک صفحه محصول و `TotalCount` را برمی‌گرداند.
- متد `FetchProductByCodeAsync(code, cancellationToken)` برای مسیر تک‌محصول و outbox/event آینده آماده است و در نبود محصول `null` برمی‌گرداند.
- DTOهای response سپیدار فقط در `DidarSyncService.Infrastructure.Sepidar` مجاز هستند.
- parsing لیست محصول سپیدار باید هم envelopeهای شیء با `items`/`Items` و هم پاسخ مستقیم آرایه‌ای مسیرهای API مستقیم سپیدار مانند `/api/Items` را قبول کند.
- پاسخ آرایه‌ای مستقیم محصول، snapshot کامل تک‌صفحه‌ای محسوب می‌شود؛ source نباید وقتی API پایین‌دستی پارامترهای paging را نادیده می‌گیرد، صفحات بعدی را تکراری درخواست کند.
- mapper سپیدار باید `ProviderProductId`، `Code`، `Title`، `Description`، `IsActive`، `StockQuantity`، `RegularPrice`، `UnitTitle`، `CategoryTitle`، `ImageUrl`، `Weight`، `RawPayload` و `RawVersionHash` را پر کند.
- `RegularPrice` از `regularPrice`، سپس `consumerFee`، سپس اولین `prices[].value` قابل استفاده resolve می‌شود.
- `StockQuantity` از `stockQuantity` و در نبود آن از `stock` resolve می‌شود.
- full snapshot باید خطاهای HTTP/fetch را propagate کند و snapshot خالی silent نسازد.

## Phase 04 Didar Product Gateway Contract

- `IDidarProductGateway` تنها contract ارسال محصول به دیدار برای core است.
- متد `FindProductByCodeAsync(code, cancellationToken)` فقط بر اساس match دقیق `Code`/`SKU`/`ProductCode` lookup می‌کند و در نبود match دقیق `null` برمی‌گرداند.
- متد `CreateProductAsync(input, cancellationToken)` محصول جدید دیدار را از `DidarProductSyncInput` می‌سازد و id محصول دیدار، request payload و response payload را برمی‌گرداند.
- متد `UpdateProductAsync(didarProductId, input, cancellationToken)` فقط محصول resolve شده از lookup همان code را update می‌کند.
- auth دیدار برای همه requestها با query string و نام پیش‌فرض `apikey` انجام می‌شود؛ هیچ header فرضی `Authorization` برای API دیدار ارسال نمی‌شود.
- lookup محصول از endpoint search رسمی محصول با payload شامل `From`، `Limit` و `Criteria` انجام می‌شود؛ criteria مقدار دقیق کد محصول source را در `Code`، `SKU`، `ProductCode` و `Keywords` می‌فرستد.
- responseهای دیدار از envelope رسمی `Response` خوانده می‌شوند و lookup محصول `Response` آرایه‌ای، `Response.List`، `Response.Product` و fallbackهای قبلی را می‌شناسد.
- نتیجه نامرتبط search دیدار نباید target update فرض شود؛ وقتی match دقیق product-code برنگردد، orchestrator محصول source را create می‌کند.
- create محصول از endpoint save تنظیم‌پذیر استفاده می‌کند؛ update از endpoint update تنظیم‌پذیر استفاده می‌کند و باید id محصول resolve شده را در route داشته باشد. اگر config قدیمی `{id}` نداشته باشد، gateway segment id را به endpoint اضافه می‌کند.
- payload رسمی محصول داخل wrapper `Product` ارسال می‌شود و فقط شامل fieldهای write تاییدشده با smoke دیدار است: `Title`، `Code`، `Unit`، مقدار صحیح JSON برای `UnitPrice`، `Description`، `IsActive` و `ProductCategoryId`؛ وقتی description منبع خالی باشد، `Description` از عنوان محصول پر می‌شود. update id محصول resolve شده را در `Product.Id` هم می‌فرستد.
- metadataهای داخلی source مانند SKU، موجودی، category title، تصویر، وزن، provider id و hash نسخه فقط در projection/history محلی نگه داشته می‌شوند و به عنوان `Product.Fields` به دیدار ارسال نمی‌شوند، چون شکل‌های metadata پشتیبانی‌نشده در product-save دیدار HTTP `400` می‌دهند.
- در write ناموفق محصول دیدار، اگر gateway پاسخ non-success بگیرد، request payload خروجی و response payload دیدار در تاریخچه sync محصول ذخیره می‌شود.
- تنظیمات gateway دیدار:
  - `DidarApi:ApiKeyQueryName`
  - `DidarApi:ProductSearchEndpoint`
  - `DidarApi:ProductSaveEndpoint`
  - `DidarApi:ProductUpdateEndpoint`
  - `DidarApi:ProductCategoriesEndpoint`
  - `DidarApi:DefaultProductCategoryId`
  - `DidarApi:SearchFromField`
  - `DidarApi:SearchLimitField`
  - `DidarApi:SearchCriteriaField`
  - `DidarApi:RetryCount`
- retry فقط برای `429` و statusهای `5xx` انجام می‌شود.
- rate-limit بر اساس `DidarApi:RateLimitPerMinute` اعمال می‌شود.

## Phase 04 Product Sync Orchestrator Contract

- `IDidarProductSyncOrchestrator.SyncActiveSnapshotAsync` projectionهای snapshot فعال provider محصول را صفحه‌به‌صفحه می‌خواند.
- `IDidarProductSyncOrchestrator.SyncSingleByCodeAsync` فقط از projection فعال همان code استفاده می‌کند و اگر projection فعال وجود نداشته باشد `null` برمی‌گرداند.
- `SyncSingleAsync` قبل از create/update، محصول را با `FindProductByCodeAsync` در دیدار lookup می‌کند.
- اگر lookup محصولی برنگرداند، orchestrator مسیر create را اجرا می‌کند.
- اگر lookup محصولی برگرداند، orchestrator همان `DidarProductId` را update می‌کند.
- محصولات بدون code، غیرفعال، بدون موجودی مثبت یا بدون قیمت مثبت طبق policy فعلی `DidarSync:ProductSync:*` با status `Skipped` ثبت می‌شوند.
- اگر آخرین history موفق/skip شده برای همان snapshot و همان values باشد، sync جدید با `Skipped` ثبت می‌شود تا اجرای مجدد snapshot active عملیات تکراری نسازد.
- خطای gateway یا persistence محصول با status `Failed` در `ProductSyncHistory` ثبت می‌شود و اجرای batch ادامه پیدا می‌کند.
- نوع sync محصول در این سرویس فقط `Normal` است و هیچ قرارداد attribute/variation اضافه نمی‌شود.

## Phase 05 Didar Order Source Contract

- `IDidarOrderSource` تنها contract دریافت سند فاکتور تاییدشده از دیدار برای core سینک سفارش است.
- متد `FetchOrdersAsync(changedAfter, statuses, maxItems, cancellationToken)` فاکتورهای تغییرکرده بعد از cursor/زمان ورودی را صفحه‌به‌صفحه می‌خواند و وقتی ظرفیت قابل پردازش باقی‌مانده ارسال شود، اندازه صفحه دیدار را به `maxItems` محدود می‌کند.
- اگر `changedAfter` ورودی `null` باشد، source مقدار cursor با نام `DidarApi:OrderCursorName` را از `SyncCursor` می‌خواند.
- ایمنی cursor فاز اصلاحی ۱۳ با درخواست فقط ظرفیت قابل پردازش باقی‌مانده سفارش جدید و جلو بردن cursor پایدار فقط بعد از نتیجه نهایی `Success` یا `Skipped` پیاده شده است. دریافت سفارش‌های retry/manual با id cursor پایدار را جلو نمی‌برد.
- متد `AdvanceProcessedCursorAsync(processedOrders, cancellationToken)` مقدار `DidarApi:OrderCursorName` را بعد از تایید outcome موفق/skipped در orchestrator تا آخرین timestamp سفارش پردازش‌شده جلو می‌برد.
- متد `FetchOrdersByIdsAsync(ids, cancellationToken)` برای retry/manual مسیرهای آینده فاکتورهای مشخص را بدون جلو بردن cursor می‌خواند.
- DTOهای response دیدار فقط در `DidarSyncService.Infrastructure.Didar` مجاز هستند.
- source دیدار به جای status معامله یا endpoint فرضی `orders` از endpointهای واقعی/تنظیم‌پذیر invoice استفاده می‌کند؛ discovery runtime از `api/deal/search_v2` شروع می‌شود و سپس header فاکتورهای تاییدشده از `AccountingInvoice/GetListByDealId` خوانده می‌شود.
- صفحه‌بندی دیدار با `Response.TotalCount` و شمارش `From + fetchedCount` متوقف می‌شود؛ صفحه ناقص فقط fallback توقف است.
- لیست invoice از `Response.List` برای endpointهای مستقیم فاکتور یا از `Response.Invoices` برای header فاکتورهای accounting دیدار خوانده می‌شود و parser فقط به `data/items/orders` محدود نیست.
- detail فاکتور accounting دیدار از `DidarApi:InvoiceGetEndpoint` خوانده و از `InvoiceResponse` شامل `Items`، `ProductCode`، `InvoiceType` و `FinalPrice` parse می‌شود.
- mapper دیدار باید `DidarOrderId` را با شناسه فاکتور دیدار، `DidarDealId` اختیاری، `DidarInvoiceId`، `OrderNumber`، status تایید فاکتور، `CreatedAt`، `UpdatedAt`، customer، billing address، `Currency`، `TotalAmount`، `DiscountAmount`، `TaxAmount`، lines و `RawPayload` پر کند.
- status filtering قبل از خروجی core اعمال می‌شود؛ statusهای مجاز از آرگومان متد یا در نبود آن از `DidarApi:ApprovedInvoiceStatuses` resolve می‌شوند.
- اگر status فاکتور تاییدشده تنظیم نشده باشد و `DidarApi:AllowAllOrderStatuses=false` باشد، fetch فاکتور دیدار خروجی خالی برمی‌گرداند و cursor را جلو نمی‌برد.
- `DidarApi:AllowAllOrderStatuses=true` فقط برای تست کنترل‌شده غیر production مجاز است؛ validation تنظیمات در production آن را رد می‌کند.
- تنظیمات source سفارش دیدار:
  - `DidarApi:InvoiceSearchEndpoint`
  - `DidarApi:InvoiceGetEndpoint`
  - `DidarApi:OrderCursorName`
  - `DidarApi:SearchFromField`
  - `DidarApi:SearchLimitField`
  - `DidarApi:SearchCriteriaField`
  - `DidarApi:ApprovedInvoiceStatuses`
  - `DidarApi:AllowAllOrderStatuses`
- `DidarApi:AllowedOrderStatuses` منسوخ است و نباید به عنوان readiness production استفاده شود.
- auth، retry و rate-limit با همان policy gateway محصول دیدار اعمال می‌شود.

## Phase 06 Order Dispatcher Contract

- `ISepidarOrderDispatcher` برای سازگاری history/orchestrator باقی می‌ماند، اما implementation ثبت‌شده نباید API سپیدار را مستقیم صدا بزند.
- `CreateOrderAsync(input, cancellationToken)` سفارش را با HTTP داخلی احرازشده به endpoint create-order سرویس `OrderService` dispatch می‌کند؛ write سپیدار مالکیت `OrderService` است.
- dispatch سفارش دیدار از `BasketId` قطعی مشتق‌شده از شناسه فاکتور دیدار استفاده می‌کند تا idempotency سرویس `OrderService` در retry مانع duplicate سفارش/quotation سپیدار شود.
- متد `CreateOrderAsync(input, cancellationToken)` تا زمان اضافه شدن contract داخلی dispatch سفارش از مسیر `CatalogService`، خطای صریح و retryable می‌دهد.
- lookup/create مستقیم customer سپیدار، ساخت quotation مستقیم، مدیریت session/header سپیدار و config endpoint مستقیم در DidarSyncService مجاز نیست.
- هر line سفارش در contract آینده همچنان باید SKU معتبر، quantity مثبت و unit price قابل resolve داشته باشد.
- resolve محصول برای validation باید از `ISepidarProductSource.FetchProductByCodeAsync` انجام شود که از `CatalogService` می‌خواند.
- فیلدهای payload موفق dispatcher برای سازگاری history باقی می‌مانند، اما بدون contract داخلی dispatch هیچ success تولید نمی‌شود.
- dispatcher خودش history سفارش را ثبت نمی‌کند؛ ثبت `Success`/`NotMapped`/`Failed` و جلوگیری از duplicate موفق در orchestrator فاز ۷ و constraint persistence انجام می‌شود.
- تنظیمات dispatcher مستقیم سپیدار حذف شده‌اند و نباید در Consul، Vault، appsettings یا `.env` DidarSyncService provision شوند.

## Phase 07 Order Sync Orchestrator Contract

- `IDidarOrderSyncOrchestrator` تنها contract ارکستریشن سفارش برای core/API/job است.
- متد `SyncPendingOrdersAsync(cancellationToken)` یک batch جدید می‌سازد، retry candidates را از `OrderSyncHistory` می‌خواند، فقط اگر ظرفیت باقی بماند سفارش‌های جدید را از `IDidarOrderSource.FetchOrdersAsync(null, null, remainingCapacity)` دریافت می‌کند و duplicateها را با `DidarOrderId` حذف می‌کند.
- contract cursor فاز اصلاحی ۱۳: `IDidarOrderSource.FetchOrdersAsync` باید `Limit` صفحه دیدار را به ظرفیت باقی‌مانده درخواستی محدود کند و هنگام fetch cursor را جلو نبرد. `SyncBatchAsync` فقط برای نتیجه‌های `Success` یا `Skipped` cursor را جلو می‌برد. retry candidateهایی که با id fetch می‌شوند هیچ‌وقت نباید cursor را جلو ببرند.
- متد `SyncBatchAsync(orders, batchId, source, cancellationToken)` هر سفارش batch را با همان `BatchId` پردازش می‌کند و شمارنده‌های `Success`، `Failed`، `Skipped`، `NotMapped` و `Processed` را برمی‌گرداند.
- متد `SyncOrderAsync(order, source, batchId, cancellationToken)` قبل از dispatch، آخرین history و success قبلی را بررسی می‌کند؛ سفارش موفق یا skip شده دوباره به سپیدار dispatch نمی‌شود.
- متد `SyncOrderByDidarOrderIdAsync(didarOrderId, source, cancellationToken)` سفارش مشخص را از `IDidarOrderSource.FetchOrdersByIdsAsync` می‌خواند و بدون تغییر cursor مسیر دستی/retry را اجرا می‌کند.
- اگر `DidarSync:OrderSync:RequireActiveProductSnapshot=true` باشد، orchestrator فقط وقتی اجرا می‌شود که history سینک اولیه محصول برای آخرین batch اولیه کامل شده باشد؛ آخرین batch اولیه باید حداقل یک row نهایی موفق/skip داشته باشد و row با وضعیت failed، pending یا processing نداشته باشد.
- retry سفارش فقط برای آخرین history با وضعیت `Pending`، `Processing`، `Failed` یا `NotMapped` انجام می‌شود و attempt تا سقف `DidarSync:OrderSync:RetryCount` بالا می‌رود.
- exception نوع `SepidarOrderDispatchMappingException` باید با status `NotMapped` ثبت شود.
- `DidarInitialProductSyncJob` با نام `DidarInitialProductSync` در `DataSyncExtension` ثبت می‌شود، از مسیر DataSync روی startup اجرا می‌شود، و داخل job با `DidarSync:Jobs:EnableInitialProductSyncOnStartup` gate می‌شود.
- initial product sync idempotent است: اگر `IProductSyncHistoryRepository.HasCompletedInitialSyncAsync` مقدار true بدهد، startup initial sync snapshot جدید نمی‌سازد و محصول dispatch نمی‌کند.
- `HasCompletedInitialSyncAsync` فقط وقتی true است که آخرین batch اولیه محصول حداقل یک row نهایی `Created`، `Updated` یا `Skipped` داشته باشد و هیچ row با statusهای `Pending`، `Processing` یا `Failed` نداشته باشد.
- `IProductSnapshotSyncRunner.RunOnceAsync(source)` snapshot سپیدار را می‌سازد و product sync را روی snapshot فعال با `isInitialSync=true` اجرا می‌کند.
- `DidarProductSnapshotDailyHostedService` وقتی `EnableProductSnapshotSchedule=true` باشد، `IProductSnapshotSyncRunner.RunOnceAsync("DailyProductSnapshotSchedule")` را در زمان `DidarSync:Jobs:ProductSnapshotRunAtLocalTime` و timezone `DidarSync:Jobs:ProductSnapshotScheduleTimeZoneId` زمان‌بندی می‌کند.
- exceptionهای دیگر باید با status `Failed` ثبت شوند و اجرای batch را برای سفارش‌های بعدی متوقف نکنند.
- پاسخ موفق dispatcher باید در `SepidarOrderId`، `SepidarInvoiceId`، `SepidarCustomerId`، `RequestPayload` و `ResponsePayload` تاریخچه ثبت شود.
- payload ورودی سفارش در صورت فعال بودن `DidarSync:OrderSync:StoreRequestPayload` در history ذخیره می‌شود.
- stack trace خطا در صورت فعال بودن `DidarSync:OrderSync:StoreStackTraces` ذخیره می‌شود.
- `DidarOrderSyncJob` با نام `DidarOrderSync` در `DataSyncExtension` ثبت می‌شود.
- job فقط وقتی اجرا می‌شود که `DidarSync:Jobs:EnableOrderSyncJob=true` و `CatalogSync:Enabled=true` باشند.
- jobهای initial product sync در startup و scheduled product snapshot contract اجرایی کامل دارند: snapshot سپیدار را می‌سازند، projectionهای فعال را sync می‌کنند و marker پایدار initial sync را در history ثبت/استفاده می‌کنند.
- endpointهای دستی سفارش:
  - `POST /v1/api/orders/sync/run`
  - `POST /v1/api/orders/sync/{didarOrderId}`
- پاسخ endpoint run شامل `BatchId`، `Success`، `Failed`، `Skipped`، `NotMapped` و `Processed` است.
- پاسخ endpoint تک‌سفارش شامل `DidarOrderId`، `OrderNumber`، `Status`، `SepidarOrderId`، `SepidarInvoiceId` و `ErrorMessage` است.
- تنظیمات سفارش:
  - `DidarSync:OrderSync:MaxOrdersPerRun`
  - `DidarSync:OrderSync:RetryCount`
  - `DidarSync:OrderSync:RequireActiveProductSnapshot`
  - `DidarSync:OrderSync:StoreRequestPayload`
  - `DidarSync:OrderSync:StoreStackTraces`
  - `DataSync:Jobs:DidarOrderSync:IntervalSeconds`
  - `DataSync:Jobs:DidarOrderSync:RunOnStartup`
  - `DataSync:Jobs:DidarOrderSync:Enabled`

## Phase 08 Outbox Contract

- `ISyncOutboxRepository` تنها contract persistence outbox برای core/API/processor است.
- typeهای outbox فقط `ProductSyncByCode` و `OrderSyncByDidarOrderId` هستند.
- key برای `ProductSyncByCode` همان product code/SKU و key برای `OrderSyncByDidarOrderId` همان `DidarOrderId` است.
- unique key outbox بر اساس `(Type, Key)` است؛ اگر history جدیدی برای همان key fail شود، `Source` جدید باعث re-open شدن item موفق قبلی می‌شود.
- `GetDueAsync(maxItems, now)` فقط آیتم‌های `Pending` یا `Failed` را که `NextAttemptAt <= now` و lock منقضی دارند برمی‌گرداند.
- `TryAcquireAsync(id, lockOwner, now, lockedUntil)` باید atomic باشد و item را `Processing` کند.
- `MarkSucceededAsync` item را `Succeeded` می‌کند، lock را پاک می‌کند و `CompletedAt` را ثبت می‌کند.
- `MarkFailedAsync` item را `Failed` می‌کند، `Attempt` را افزایش می‌دهد، lock را پاک می‌کند و `NextAttemptAt` بعدی را ذخیره می‌کند.
- `RetryAsync` برای retry دستی item را `Pending` می‌کند، lock/completed state را پاک می‌کند و `NextAttemptAt` را به زمان درخواست تغییر می‌دهد.
- `DidarSyncOutboxHostedService` با `DidarSync:Outbox:Enabled` فعال می‌شود و interval، batch size، lock duration و backoff را از `DidarSync:Outbox` می‌خواند.
- processor محصول، آخرین failedهای `ProductSyncHistory` را تا سقف `DidarSync:ProductSync:RetryCount` seed می‌کند.
- processor سفارش، آخرین retryableهای `OrderSyncHistory` را تا سقف `DidarSync:OrderSync:RetryCount` seed می‌کند، اما اگر `DidarSync:Jobs:EnableOrderSyncJob=true` باشد سفارش را به outbox seed/process نمی‌کند.
- اجرای outbox محصول به marker تکمیل initial product sync وابسته نیست؛ باید آخرین rowهای failed در `ProductSyncHistory` را replay کند تا upsertهای ناموفق دیدار حتی وقتی batch اولیه هنوز ناقص است دوباره تلاش شوند.
- اجرای outbox سفارش تا زمانی که `IProductSyncHistoryRepository.HasCompletedInitialSyncAsync` مقدار true ندهد defer می‌شود، چون mapping سفارش همچنان به readiness محصول وابسته است.
- `HasCompletedInitialSyncAsync` فقط batch اولیه کامل و بدون failed/in-flight را marker معتبر می‌داند.
- product outbox ابتدا از `IDidarProductSyncOrchestrator.SyncSingleByCodeAsync(code, "Outbox")` استفاده می‌کند؛ اگر projection فعال وجود نداشت، محصول را از آخرین history/request payload ناموفق بازسازی می‌کند و با `SyncSingleAsync` دوباره برای upsert در دیدار می‌فرستد.
- order outbox از `IDidarOrderSyncOrchestrator.SyncOrderByDidarOrderIdAsync(didarOrderId, "Outbox")` استفاده می‌کند.
- backoff شکست outbox نمایی است: `DidarSync:Outbox:BaseDelaySeconds * 2^(attempt-1)` تا سقف `DidarSync:Outbox:MaxDelayMinutes` همراه jitter کوچک.
- endpointهای outbox:
  - `GET /v1/api/outbox?status={status}&limit={limit}`
  - `POST /v1/api/outbox/{id}/retry`
- پاسخ list outbox شامل `Id`، `Type`، `Key`، `Status`، `Attempt`، `NextAttemptAt`، `CreatedAt`، `LastAttemptAt`، `Source`، `LastErrorMessage`، `LockedUntil`، `LockOwner` و `CompletedAt` است.
- در فاز ۸ webhook/event inbound controller اضافه نمی‌شود مگر contract قطعی provider موجود باشد.

## Phase 09 Runtime Hardening Contract

- `DidarSyncStartupDependencyInitializer` در startup وب اجرا می‌شود و قبل از `UseSwaggerExtension`/`MapControllers` دیتابیس را آماده می‌کند.
- `DidarSyncDbInitializer` migrationهای pending را با `MigrateAsync` اعمال می‌کند و در نبود migration جدید `EnsureCreatedAsync` را اجرا می‌کند.
- خطاهای `DbException`، `SqlException`، `NpgsqlException` و `TimeoutException` به عنوان خطای اتصال دیتابیس retryable شناخته می‌شوند.
- فاصله retry startup از `DidarSync:Startup:RetryDelaySeconds` خوانده می‌شود و حداقل ۱ ثانیه است.
- JWT از `JwtSecurityExtension` ثبت می‌شود و اعتبارسنجی issuer/audience/secret بر اساس گروه `Jwt` و env `JWT_SECRET` انجام می‌شود.
- policy `DidarSyncWrite` نقش `SuperAdmin` یا scope `didarsync.write` را قبول می‌کند.
- policy `DidarSyncRead` نقش `SuperAdmin` یا scopeهای `didarsync.read` و `didarsync.write` را قبول می‌کند.
- endpointهای `POST /v1/api/products/sync/*` و `POST /v1/api/orders/sync/*` با `DidarSyncWrite` محافظت می‌شوند.
- `GET /v1/api/outbox` با `DidarSyncRead` و `POST /v1/api/outbox/{id}/retry` با `DidarSyncWrite` محافظت می‌شوند.
- `ServiceAuthExtension` در API ثبت می‌شود و client نام‌دار `CatalogService` از `AddServiceAuth` استفاده می‌کند.
- auth دیدار provider-specific است و از `DidarApi:ApiKey` به عنوان query string با نام `DidarApi:ApiKeyQueryName` استفاده می‌کند.
- `MessagingExtension`، `EventBusExtension` و `AddServiceEventAuth` در composition root ثبت می‌شوند؛ consume کردن event فقط با `EventBus:ConsumerEnabled=true` فعال می‌شود.
- `DidarSyncRetentionCleanupHostedService` با `DidarSync:Cleanup:Enabled` کنترل می‌شود.
- cleanup اگر `DidarSync:Cleanup:RunOnStartup=true` باشد یک بار در startup اجرا می‌شود و سپس با `DidarSync:Cleanup:IntervalHours` تکرار می‌شود.
- cleanup این داده‌ها را حذف می‌کند:
  - `ProductSyncHistory`های تکمیل‌شده قدیمی‌تر از `ProductHistoryRetentionDays`
  - `OrderSyncHistory`های تکمیل‌شده و غیر `Success` قدیمی‌تر از `OrderHistoryRetentionDays`
  - `WebhookHistory`های قدیمی‌تر از `WebhookHistoryRetentionDays`
  - `SyncOutbox`های `Succeeded` قدیمی‌تر از `OutboxRetentionDays`
- cleanup successهای قدیمی جایگزین‌شده را حذف می‌کند، اما آخرین success هر سفارش دیدار را به‌عنوان رکورد معتبر idempotency همیشه نگه می‌دارد.
- retention پیش‌فرض cleanup برابر ۲۴ ساعت است و در هر تراکنش حداکثر `BatchSize` رکورد با مکث `BatchDelayMilliseconds` بین batchها حذف می‌شود.
- snapshotهای غیرفعال قدیمی‌تر از `ProductSnapshotRetentionDays` حذف می‌شوند؛ projectionهای آن‌ها ابتدا batch‌شده پاک می‌شوند و snapshot فعال هرگز حذف نمی‌شود.
- startup فقط recovery model دیتابیس اختصاصی DidarSync را روی `SIMPLE` قرار می‌دهد تا فضای transaction log بازاستفاده شود.

## Domain Models

- `DidarProductSyncInput`
  - `ProviderProductId`
  - `Code`
  - `Title`
  - `Description`
  - `IsActive`
  - `StockQuantity`
  - `RegularPrice`
  - `UnitTitle`
  - `CategoryTitle`
  - `ImageUrl`
  - `Weight`
  - `SnapshotId`
  - `RawVersionHash`
- `DidarOrderSyncInput`
  - `DidarOrderId`
  - `OrderNumber`
  - `Status`
  - `CreatedAt`
  - `UpdatedAt`
  - `Customer`
  - `BillingAddress`
  - `Currency`
  - `TotalAmount`
  - `DiscountAmount`
  - `TaxAmount`
  - `Items`
  - `RawPayload`
- `DidarOrderCustomerInput`
  - `DidarCustomerId`
  - `FullName`
  - `Mobile`
  - `Phone`
  - `Email`
- `DidarOrderAddressInput`
  - `Province`
  - `City`
  - `AddressLine`
  - `PostalCode`
- `DidarOrderLineInput`
  - `DidarProductId`
  - `Sku`
  - `Title`
  - `Quantity`
  - `UnitPrice`
  - `DiscountAmount`
  - `TaxAmount`

## Ports

- `ISepidarProductSource`
  - `FetchAllProductsForSnapshotAsync(page, pageSize, cancellationToken)`
  - `FetchProductByCodeAsync(code, cancellationToken)`
- `IDidarProductGateway`
  - `FindProductByCodeAsync(code, cancellationToken)`
  - `CreateProductAsync(input, cancellationToken)`
  - `UpdateProductAsync(didarProductId, input, cancellationToken)`
- `IDidarOrderSource`
  - `FetchOrdersAsync(changedAfter, statuses, maxItems, cancellationToken)`
  - `FetchOrdersByIdsAsync(ids, cancellationToken)`
- `ISepidarOrderDispatcher`
  - `CreateOrderAsync(input, cancellationToken)`
- `IProductSnapshotBuilder`
  - `BuildSnapshotAsync(cancellationToken)`
- `IDidarProductSyncOrchestrator`
  - `SyncActiveSnapshotAsync(cancellationToken)`
  - `SyncBatchAsync(products, isInitialSync, batchId, source, cancellationToken)`
  - `SyncSingleAsync(product, source, isInitialSync, batchId, cancellationToken)`
  - `SyncSingleByCodeAsync(code, source, cancellationToken)`
- `IDidarOrderSyncOrchestrator`
  - `SyncPendingOrdersAsync(cancellationToken)`
  - `SyncBatchAsync(orders, batchId, source, cancellationToken)`
  - `SyncOrderAsync(order, source, batchId, cancellationToken)`
  - `SyncOrderByDidarOrderIdAsync(didarOrderId, source, cancellationToken)`
- `ISyncOutboxRepository`
  - `EnqueueAsync(type, key, source, nextAttemptAt, cancellationToken)`
  - `GetPageAsync(maxItems, status, cancellationToken)`
  - `GetDueAsync(maxItems, now, cancellationToken)`
  - `TryAcquireAsync(id, lockOwner, now, lockedUntil, cancellationToken)`
  - `MarkSucceededAsync(id, completedAt, cancellationToken)`
  - `MarkFailedAsync(id, now, nextAttemptAt, errorMessage, stackTrace, cancellationToken)`
  - `RetryAsync(id, nextAttemptAt, source, cancellationToken)`

## Project And DI Contract

- پروژه‌های سرویس:
  - `DidarSyncService.Api`
  - `DidarSyncService.Application`
  - `DidarSyncService.Domain`
  - `DidarSyncService.Infrastructure`
  - `DidarSyncService.Infrastructure.Sepidar`
  - `DidarSyncService.Infrastructure.Didar`
- `DidarSyncService.Api` فقط composition root است و به `Application`، `Infrastructure`، `Logging` و `Swagger` reference دارد.
- `DidarSyncService.Application` options و contractهای core را نگه می‌دارد و به DTOهای Didar/Sepidar وابسته نمی‌شود.
- `DidarSyncService.Domain` مستقل از framework و provider باقی می‌ماند.
- `DidarSyncService.Infrastructure` DI عمومی سرویس را register می‌کند و providerهای Didar/Sepidar را به composition root معرفی می‌کند.
- `DidarSyncService.Infrastructure.Sepidar` فقط تنظیمات و clientهای سپیدار را register می‌کند.
- `DidarSyncService.Infrastructure.Didar` فقط تنظیمات و clientهای دیدار را register می‌کند.
- policy عملیاتی سرویس در فاز scaffold با نام `DidarSync` تعریف شده است و در فاز runtime با JWT کامل سخت‌گیرانه می‌شود.

## Product Contract

- SKU/code تنها کلید idempotency محصول بین Sepidar و Didar است.
- create محصول فقط زمانی مجاز است که lookup در دیدار محصولی با همان code پیدا نکند.
- update محصول فقط برای محصول resolve شده با code یکسان انجام می‌شود.
- duplicate code در source سپیدار خطای validation است و باید snapshot را failed کند، مگر اینکه policy فاز mapping برای انتخاب آخرین نسخه تصویب شود.
- تاریخچه sync باید `ProviderProductId`، `ProviderProductCode`، `DidarProductId`، `SnapshotId`، `Status`، `RegularPrice` و `StockQuantity` را ذخیره کند.
- هیچ contract مربوط به attribute، variation، parent SKU یا term وجود ندارد.

## Product Snapshot Contract

- `POST /v1/api/products/sync/snapshot` از `IProductSnapshotBuilder.BuildSnapshotAsync` استفاده می‌کند.
- `POST /v1/api/products/sync/run` از `IDidarProductSyncOrchestrator.SyncActiveSnapshotAsync` استفاده می‌کند و snapshot فعال را به دیدار sync می‌کند.
- `POST /v1/api/products/sync/{code}` از projection فعال همان code استفاده می‌کند و اگر projection فعال وجود نداشته باشد `404` برمی‌گرداند.
- `POST /v1/api/orders/sync/run` سفارش‌های جدید و retryable را پردازش می‌کند.
- `POST /v1/api/orders/sync/{didarOrderId}` سفارش مشخص را بدون تغییر cursor پردازش می‌کند و در نبود سفارش یا gate آماده‌نبودن product snapshot مقدار `404` برمی‌گرداند.
- run موفق ابتدا snapshot با وضعیت `Building` می‌سازد، projectionهای snapshot جدید را ذخیره می‌کند، snapshot جدید را `Completed` و `IsActive=true` می‌کند، snapshot فعال قبلی را `Archived` می‌کند و projectionهای قبلی را soft-delete می‌کند.
- duplicate code در دیتاست سپیدار قبل از ذخیره projectionها validation می‌شود و snapshot جاری را `Failed` می‌کند.
- خطای fetch، parse یا persistence باید snapshot جاری را `Failed` کند، پیام خطا را در `ProductSnapshot.ErrorMessage` ثبت کند و exception را دوباره throw کند.
- پاسخ endpoint دستی شامل `Id`، `Provider`، `Version`، `Status`، `IsActive`، `TotalProducts`، `FailedProducts`، `StartedAt`، `CompletedAt` و `ErrorMessage` است.
- پاسخ endpoint sync run شامل `BatchId`، `Created`، `Updated`، `Failed`، `Skipped` و `Processed` است.
- پاسخ endpoint sync تک‌محصول شامل `ProviderProductCode`، `DidarProductId`، `Status` و `ErrorMessage` است.

## Order Contract

- idempotency سفارش بر اساس `DidarOrderId` و در صورت وجود `OrderNumber` انجام می‌شود.
- سفارش فقط برای statusهای پیکربندی‌شده پردازش می‌شود.
- سفارش با آیتم بدون SKU یا SKU ناموجود در سپیدار با وضعیت `NotMapped` ذخیره می‌شود.
- سفارش با مشتری ناقص باید بر اساس policy پیکربندی‌شده یا مشتری را create/resolve کند یا `NotMapped` شود.
- موفقیت dispatcher سپیدار باید شناسه سفارش/فاکتور سپیدار و شناسه مشتری resolve شده را برگرداند.
- تاریخچه sync باید request payload، response payload، error و attempt را طبق تنظیمات retention ذخیره کند.

## Persistence Contract

- schema قطعی فاز persistence: `didar`.
- جداول اصلی:
  - `didar.ProductSnapshot`
  - `didar.ProductProjection`
  - `didar.ProductSyncHistory`
  - `didar.OrderSyncHistory`
  - `didar.WebhookHistory`
  - `didar.SyncOutbox`
  - `didar.SyncCursor`
- snapshot فعال باید unique باشد: فقط یک snapshot فعال برای provider محصول.
- projection فعال باید با `(SnapshotId, ProviderProductCode)` unique باشد.
- تاریخچه موفق سفارش باید جلوی ایجاد سفارش تکراری در سپیدار را بگیرد.
- `didar.ProductSnapshot`
  - کلید اصلی: `Id`.
  - unique: `(Provider, Version)`.
  - filtered unique: `(Provider, IsActive)` فقط برای `IsActive = true`.
  - statusها: `Building`، `Completed`، `Failed`، `Archived`.
- `didar.ProductProjection`
  - کلید اصلی: `Id`.
  - foreign key: `SnapshotId -> didar.ProductSnapshot.Id` با cascade delete.
  - filtered unique: `(SnapshotId, ProviderProductCode)` فقط برای projectionهای حذف‌نشده.
  - فیلدهای source: `ProviderProductId`، `ProviderProductCode`، `ProductTitle`، `StockQuantity`، `RegularPrice`، `UnitTitle`، `CategoryTitle`، `ImageUrl`، `Weight`، `RawVersionHash` و `RawPayload`.
- `didar.ProductSyncHistory`
  - foreign key اختیاری: `SnapshotId -> didar.ProductSnapshot.Id` با set null.
  - statusها: `Pending`، `Processing`، `Created`، `Updated`، `Failed`، `Skipped`.
  - فیلدهای تاریخچه: `ProviderProductId`، `ProviderProductCode`، `DidarProductId`، `Status`، `RegularPrice`، `StockQuantity`، `Attempt`، `RequestPayload`، `ResponsePayload`، `ErrorMessage`، `ErrorStackTrace` و `BatchId`.
- `didar.OrderSyncHistory`
  - statusها: `Pending`، `Processing`، `Success`، `Failed`، `Skipped`، `NotMapped`.
  - filtered unique: `DidarOrderId` فقط برای ردیف‌های `Success` تا سفارش موفق دوباره در سپیدار ایجاد نشود.
  - فیلدهای تاریخچه: `DidarOrderId`، `OrderNumber`، `DidarStatus`، `SepidarOrderId`، `SepidarInvoiceId`، `SepidarCustomerId`، `Attempt`، `RequestPayload`، `ResponsePayload`، `ErrorMessage`، `ErrorStackTrace` و `BatchId`.
- `didar.SyncOutbox`
  - unique: `(Type, Key)`.
  - typeها: `ProductSyncByCode` و `OrderSyncByDidarOrderId`.
  - statusها: `Pending`، `Processing`، `Failed`، `Succeeded`.
- `didar.SyncCursor`
  - unique: `Name`.
  - cursor می‌تواند مقدار string، datetime یا long داشته باشد.

## API Contract

- `GET /v1/api/health`
- `POST /v1/api/products/sync/snapshot`
- `POST /v1/api/products/sync/run`
- `POST /v1/api/products/sync/{code}`
- `GET /v1/api/products/history`
- `POST /v1/api/orders/sync/run`
- `POST /v1/api/orders/sync/{didarOrderId}`
- `GET /v1/api/orders/history`
- `GET /v1/api/outbox`
- `POST /v1/api/outbox/{id}/retry`
- همه endpointهای عملیاتی باید JWT و policy اختصاصی read/write داشته باشند.
- endpoint سلامت بدون auth است و payload پایه شامل `status`، `service` و `timestamp` برمی‌گرداند.

## Runtime Configuration Contract

- `DidarSync:ProductSourceProvider`
- `DidarSync:ProductDestinationProvider`
- `DidarSync:OrderSourceProvider`
- `DidarSync:OrderDestinationProvider`
- `DidarSync:Startup:RetryDelaySeconds`
- `DidarSync:Jobs:EnableInitialProductSyncOnStartup`
- `DidarSync:Jobs:EnableProductSnapshotSchedule`
- `DidarSync:Jobs:ProductSnapshotRunAtLocalTime`
- `DidarSync:Jobs:ProductSnapshotScheduleTimeZoneId`
- `DidarSync:Jobs:EnableOrderSyncJob`
- `DidarSync:Jobs:OrderSyncIntervalSeconds`
- `DidarSync:ProductSync:MaxProductsPerRun`
- `DidarSync:ProductSync:MaxDestinationBulkSize`
- `DidarSync:ProductSync:RetryCount`
- `DidarSync:ProductSync:RequirePositiveStock`
- `DidarSync:ProductSync:RequirePositivePrice`
- `DidarSync:Outbox:Enabled`
- `DidarSync:Outbox:PollIntervalSeconds`
- `DidarSync:Outbox:MaxItemsPerCycle`
- `DidarSync:Outbox:LockSeconds`
- `DidarSync:Outbox:BaseDelaySeconds`
- `DidarSync:Outbox:MaxDelayMinutes`
- `DidarSync:Cleanup:Enabled`
- `DidarSync:Cleanup:RunOnStartup`
- `DidarSync:Cleanup:IntervalHours`
- `DidarSync:Cleanup:ProductHistoryRetentionDays`
- `DidarSync:Cleanup:OrderHistoryRetentionDays`
- `DidarSync:Cleanup:WebhookHistoryRetentionDays`
- `DidarSync:Cleanup:OutboxRetentionDays`
- `Jwt:*`
- `Messaging:*`
- `CatalogSync:*`
- `DidarApi:*`
- `DidarSyncDb:*`
- `ServiceAuth:*`
- `ServiceDiscovery:Services:Identity`: هدف discovery-first برای مصرف‌کننده Identity؛ کلید legacy یعنی `IDENTITY_BASE_URL` به عنوان fallback سازگاری باقی می‌ماند.
- `CATALOG_BASE_URL`: fallback سازگاری برای خواندن محصول از `CatalogService`.
- `EventBus:*`
- تنظیمات runtime غیرحساس باید با نام slash-separated kebab-case زیر prefix سرویس DidarSync در Consul provision شوند و در runtime به کلیدهای PascalCase داخل `IConfiguration` تبدیل شوند.
- secretها باید در Vault با کلیدهای UPPER_CASE و single underscore provision شوند؛ شامل `DIDAR_API_KEY`، password دیتابیس، JWT secret، service auth client secret، provider tokenها و هر مقدار credential-like.
- کلیدهای فقط bootstrap/environment عبارتند از `ASPNETCORE_ENVIRONMENT`، `ASPNETCORE_URLS`، `DIDARSYNC_APP_VERSION`، `CONSUL_HTTP_ADDR`، `CONSUL_HTTP_TOKEN`، `CONFIG_CENTER_PREFIX`، `VAULT_ADDR`، `VAULT_TOKEN` و `SECRET_STORE_PATH`.
- این spec صریحاً fallback مستقیم `SEPIDAR_BASE_URL` را برای DidarSyncService حذف می‌کند، چون DidarSyncService نباید API سپیدار را مستقیم صدا بزند. `CATALOG_BASE_URL` جایگزین آن برای خواندن محصول از `CatalogService` است.
- evidence ناقص Problem 03 در 2026-06-01: خواندن app-config از Consul با HTTP `200`، خواندن secret از Vault با HTTP `200`، و provisioning کلیدهای discovery consumer برای Identity/Sepidar زیر Consul انجام شد.
- تکمیل migration همچنان نیازمند verification مقدارهای merge شده از داخل سرویس در حال اجرا، check passing در Consul discovery برای DidarSyncService و یک smoke endpoint وابسته به config/secret است.

## Phase 01 Config Defaults

- `DidarSync:ProductSourceProvider`: `CatalogService`
- `DidarSync:ProductDestinationProvider`: `Didar`
- `DidarSync:OrderSourceProvider`: `Didar`
- `DidarSync:OrderDestinationProvider`: `Sepidar`
- `DidarSync:Startup:RetryDelaySeconds`: `10`
- `DidarSync:Jobs:EnableInitialProductSyncOnStartup`: `false`
- `DidarSync:Jobs:EnableProductSnapshotSchedule`: `false`
- `DidarSync:Jobs:EnableOrderSyncJob`: `false`
- `DidarSyncDb:Provider`: `Postgres`
- `Swagger` document title: `DidarSyncService API`
- `EventBus:Enabled`: `false`

## Phase 09 Config Defaults

- `Jwt:Issuer`: `IdentityService`
- `Jwt:Audience`: `IdentityClients`
- `DidarSync:Cleanup:Enabled`: `true`
- `DidarSync:Cleanup:RunOnStartup`: `false`
- `DidarSync:Cleanup:IntervalHours`: `24`
- `DidarSync:Cleanup:ProductHistoryRetentionDays`: `30`
- `DidarSync:Cleanup:OrderHistoryRetentionDays`: `30`
- `DidarSync:Cleanup:WebhookHistoryRetentionDays`: `30`
- `DidarSync:Cleanup:OutboxRetentionDays`: `14`
- `Messaging:DefaultProvider`: `RabbitMQ`
- `ServiceAuth:Scope`: `catalog.read order.write`
- `ServiceAuth:EventAuthRequiredScope`: `event.publish`

## Phase 03 Config Defaults

- `CatalogSync:ProductEndpoint`: `v1/api/Product`
- `CatalogSync:ProductByCodeEndpointTemplate`: `v1/api/Product/ByCode/{code}`
- `CatalogSync:DefaultStockId`: اگر مقدار داشته باشد به query دریافت محصول اضافه می‌شود.

## Phase 04 Config Defaults

- `DidarApi:RetryCount`: `3`
- `DidarApi:ApiKeyQueryName`: `apikey`
- `DidarApi:ProductSearchEndpoint`: `api/product/search`
- `DidarApi:ProductSaveEndpoint`: `api/product/save`
- `DidarApi:ProductUpdateEndpoint`: `api/product/save`
- `DidarApi:ProductCategoriesEndpoint`: `api/product/categories`
- `DidarApi:DefaultProductCategoryId`: مقدار وابسته به محیط؛ بعد از migration runtime اگر غیرحساس باشد باید در Consul app-config باشد، نه به عنوان default سخت local.
- `DidarApi:SearchFromField`: `From`
- `DidarApi:SearchLimitField`: `Limit`
- `DidarApi:SearchCriteriaField`: `Criteria`

## Phase 05 Config Defaults

- `DidarApi:InvoiceSearchEndpoint`: `api/deal/search_v2`
- `DidarApi:InvoiceGetEndpoint`: `api/AccountingInvoice/Get`
- `DidarApi:InvoiceListByDealEndpoint`: `api/AccountingInvoice/GetListByDealId`
- `DidarApi:InvoiceSellerInfoEndpoint`: `api/AccountingInvoice/GetSellerInfo`
- `DidarApi:OrderCursorName`: `DidarApprovedInvoices.ChangedAfter`
- `DidarApi:ApprovedInvoiceStatuses`: خالی بودن یعنی fetch فاکتور غیرفعال است، مگر اینکه `DidarApi:AllowAllOrderStatuses=true` باشد؛ فاکتورهای accounting production دیدار در حال حاضر برای سند فاکتور تاییدشده/لغونشده مقدار `Invoice` دارند.
- `DidarApi:AllowedOrderStatuses`: منسوخ است؛ status معامله readiness معتبر production نیست.
- `DidarApi:AllowAllOrderStatuses`: مقدار پیش‌فرض `false` است و فقط برای تست کنترل‌شده غیر production مجاز است. startup در production وقتی این گزینه فعال باشد یا هیچ status فاکتور تاییدشده‌ای وجود نداشته باشد fail-fast می‌شود.

## External API Discovery Contract

- smoke read-only تاریخ 2026-05-30 تایید کرد:
  - `api/product/search` با payload `From`/`Limit`/`Criteria` و query string `apikey` با HTTP 200 پاسخ می‌دهد.
  - `api/product/categories` با query string `apikey` با HTTP 200 پاسخ می‌دهد و category production فعلی را با `Id` و `Title` برمی‌گرداند.
  - `api/product/save` با wrapper `Product` و `ProductCategoryId` معتبر با HTTP 200 محصول تستی ساخت.
  - نمونه product search بعد از write مقدار `Response` آرایه‌ای شامل محصول ساخته‌شده، `Category`, `ProductCategoryId`, `ProductPrices` و `Variants` برگرداند؛ parser باید `Response` آرایه‌ای را به عنوان لیست محصول بپذیرد.
  - `api/deal/search` با payload `From`/`Limit`/`Criteria` و query string `apikey` با HTTP 200 پاسخ می‌دهد.
  - نمونه فعلی deal search شیء `Response` شامل `TotalCount` و `List` خالی برگرداند؛ deal search فقط context تاریخی discovery است و readiness سینک سفارش نیست.
- جزئیات Criteria نهایی معامله و mapping سفارش باید در فاز integration با sandbox دیدار verify و در صورت نیاز در تنظیمات/mapping تکمیل شود.
- قبل از Done شدن فاز ۱۰، این موارد باید از نمونه‌های sanitize شده استخراج و در همین فایل ثبت شوند:
  - شکل endpoint/criteria قابل قبول برای invoice search و marker نهایی فاکتور تاییدشده.
  - نام fieldهای قطعی deal/order برای شناسه، شماره، stage/status/marker، تاریخ ایجاد/ویرایش و مبالغ.
  - مسیر قطعی line itemها و نام fieldهای SKU، quantity، unit price، discount و tax.
  - مسیر قطعی customer و address در response دیدار.
- آداپتر Didar پشت `IDidarProductGateway` و `IDidarOrderSource` mockable باقی می‌ماند.
- هیچ endpoint دیدار نباید مستقیم در Application یا Domain hard-code شود.

## Didar Sandbox Smoke Contract

- ابزار smoke مستقل در `DidarSyncService.Tools.DidarSmoke` قرار دارد و به دیتابیس یا سرویس runtime وابسته نیست.
- تنظیمات الزامی اجرای smoke:
  - `DIDAR_API_BASE_URL`
  - `DIDAR_API_KEY`
- تنظیمات اختیاری اجرای smoke:
  - `DIDAR_API_KEY_QUERY_NAME`: پیش‌فرض `apikey`
  - `DIDAR_PRODUCT_SEARCH_ENDPOINT`: پیش‌فرض `api/product/search`
  - `DIDAR_PRODUCT_SAVE_ENDPOINT`: پیش‌فرض `api/product/save`
  - `DIDAR_DEAL_SEARCH_ENDPOINT`: پیش‌فرض `api/deal/search`
  - `DIDAR_DEAL_GET_ENDPOINT`: پیش‌فرض `api/deal/get/{id}`
  - `DIDAR_SEARCH_FROM_FIELD`: پیش‌فرض `From`
  - `DIDAR_SEARCH_LIMIT_FIELD`: پیش‌فرض `Limit`
  - `DIDAR_SEARCH_CRITERIA_FIELD`: پیش‌فرض `Criteria`
  - `DIDAR_SMOKE_PRODUCT_CODE`
  - `DIDAR_SMOKE_DEAL_ID`
  - `DIDAR_SMOKE_ENABLE_WRITE`
  - `DIDAR_SMOKE_WRITE_PRODUCT_CODE`
  - `DIDAR_SMOKE_WRITE_DIDAR_PRODUCT_ID`
  - `DIDAR_SMOKE_SAMPLES_DIR`
- خروجی‌های smoke باید sanitize شده و بدون secret در `docs/specs/integration-samples/` ذخیره شوند.
- در نبود `DIDAR_API_BASE_URL` یا `DIDAR_API_KEY`، runner باید با exit code غیرموفق متوقف شود و فقط summary sanitize شده preflight بنویسد.
- خطاهای HTTP/network نباید اجرای کل runner را crash کنند؛ هر smoke باید نتیجه failed و response/error sanitize شده ثبت کند.
- query string، API key، token، password، secret و مقدار `apikey` داخل endpoint، response، raw body و messageهای خطا باید از خروجی‌ها حذف یا redacted شوند.

## Last Updated

- 2026-06-02
