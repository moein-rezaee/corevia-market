[English](./11-didar-api-alignment-roadmap.md) | [فارسی](./11-didar-api-alignment-roadmap.fa.md)

# Didar API Alignment Correction Roadmap

این roadmap بعد از بازبینی پیاده‌سازی فعلی با مستندات عمومی دیدار و راهنمای اتصال دیدار/سپیدار نوشته شده است. هدف، اصلاح contractهای بیرونی بدون تغییر مرزهای core است.

## Sources Reviewed

- `https://didar.me/api-help/`
- `https://support.didar.me/docs/اتصال-دیدار-به-نرم-افزار-حسابداری-سپید/`
- Postman Documenterهای محصولات و معامله که از صفحه API Help دیدار لینک شده‌اند.

## Review Result

منطق داخلی سرویس برای snapshot، history، retry، outbox و idempotency قابل دفاع است، اما آداپتر Didar هنوز با شکل واقعی API دیدار هم‌راستا نیست. این سرویس باید پیاده‌سازی کامل و مستقل معادل سینک سپیدار/دیدار باشد، نه مکمل integration رسمی دیدار. مستند API دیدار نشان می‌دهد auth با query string `apikey` انجام می‌شود، پاسخ‌ها عموما داخل `Response` قرار می‌گیرند، خروجی search شامل `Response.TotalCount` و `Response.List` است، و paging با `From` و `Limit` انجام می‌شود. پیاده‌سازی فعلی پیش‌فرض‌های REST فرضی مثل header `Authorization`، مسیرهای `v1/api/products` و queryهای `page/pageSize/statuses` دارد.

## Confirmed Gaps

### Gap 01 - Didar API Authentication Shape

Severity: Critical

Current:

- `DidarApi:ApiKeyHeaderName` پیش‌فرض `Authorization` است.
- `DidarProductGateway` و `DidarOrderSource` API key را header/Bearer می‌فرستند.

Expected:

- Didar API key باید به query string با نام `apikey` اضافه شود.
- auth باید برای همه requestهای دیدار، اعم از search/create/update، یکسان و قابل تست باشد.

### Gap 02 - Didar Search Envelope And Paging

Severity: Critical

Current:

- order source از GET با queryهای `page` و `pageSize` استفاده می‌کند.
- parser فقط `data/items/orders` را می‌شناسد و `Response.List` را نمی‌خواند.
- توقف paging با `fetchedOrders.Count < pageSize` است.

Expected:

- search باید با payload شامل `From`، `Limit` و `Criteria` انجام شود.
- response search باید از `Response.List` خوانده شود.
- پایان paging باید با `Response.TotalCount` و شمارش `From + count` کنترل شود.

### Gap 03 - Product Gateway Endpoints And Payload

Severity: High

Current:

- مسیرهای پیش‌فرض محصول فرضی هستند: `v1/api/products/by-code/{code}`، `v1/api/products` و `v1/api/products/{id}`.
- payload create/update با فیلدهای camelCase عمومی ساخته می‌شود.

Expected:

- endpointهای product باید با Postman collection رسمی Didar قطعی شوند.
- payload باید با فیلدهای واقعی محصول دیدار ساخته شود، نه با contract فرضی.
- lookup باید از search رسمی محصول با Criteria کد/SKU استفاده کند.

### Gap 04 - Order Source Semantics

Severity: High

Current:

- سفارش به عنوان endpoint `orders` فرض شده است.
- statusهای `Won`، `Paid` و `ReadyToSync` روی سفارش فرض شده‌اند.

Expected:

- در دیدار مفهوم اصلی فروش معمولا `Deal`/`معامله` است و فاکتور/پیش‌فاکتور داخل پرونده معامله صادر می‌شود.
- باید مشخص شود ورودی sync سفارش از `Deal`، invoice/pre-invoice، یا فیلدهای اضافه/مرحله کاریز می‌آید.
- allowed statuses باید به مقادیر واقعی دیدار تبدیل شود؛ مثال: مرحله/وضعیت معامله یا marker سفارشی، نه status فرضی سفارش.

### Gap 05 - Sepidar Direction And Responsibility

Severity: Medium

Current:

- سرویس ما سفارش دیدار را مستقیما به Sepidar gateway/adapter داخلی dispatch می‌کند.

Expected:

- تصمیم معماری قطعی است: سرویس ما جایگزین کامل integration رسمی دیدار-سپیدار برای دامنه داده پیکربندی‌شده است.
- Sepidar dispatcher فعلی باید مسیر ایجاد سفارش/فاکتور سپیدار را کامل و idempotent کند.
- integration رسمی دیدار-سپیدار نباید برای همان tenant/company و همان سفارش‌ها write path موازی داشته باشد.
- در runtime باید با history موفق، unique constraint و payload idempotent جلوی duplicate داخلی گرفته شود؛ duplicate خارجی فقط با غیرفعال کردن write path موازی قابل کنترل است.

## Correction Phase 11 - Didar API Contract Alignment

Status: Implemented and Unit-Verified - 2026-05-31; live deal sample and final order field mapping still pending

### Goal

هم‌راستا کردن آداپتر دیدار با contract واقعی API دیدار و حذف endpoint/auth/paging فرضی.

### Implemented Deliverables

- `DidarApiOptions` با contract واقعی:
  - `BaseUrl`
  - `ApiKey`
  - `ApiKeyQueryName = apikey`
  - `ProductSearchEndpoint`
  - `ProductSaveEndpoint`
  - `ProductUpdateEndpoint`
  - `DealSearchEndpoint`
  - `DealGetEndpoint`
  - `SearchFromField = From`
  - `SearchLimitField = Limit`
  - `SearchCriteriaField = Criteria`
- helper مشترک `DidarApiRequestBuilder` برای افزودن `apikey` به query string و ساخت requestهای JSON.
- helper مشترک `DidarApiEnvelopeParser` برای خواندن `Response`، `Response.List` و `Response.TotalCount`.
- تغییر lookup محصول به search رسمی با Criteria کد/SKU.
- تغییر create/update محصول به endpointهای تنظیم‌پذیر product save/update دیدار؛ payload فعلی هنوز تا تایید sandbox، سازگار/محافظه‌کارانه است نه mapping قطعی fieldهای رسمی.
- تغییر order source از `orders` فرضی به `DealSearchEndpoint`/`DealGetEndpoint` تنظیم‌پذیر با `From`/`Limit` و `Response.List`.
- تست unit برای lookup/create/update gateway محصول دیدار اضافه شد تا request search با `From`/`Limit`/`Criteria`، auth query string `apikey`، خواندن `Response.List` و payload محافظه‌کارانه save/update پوشش داده شود.
- تست unit مسیر `FetchOrdersByIdsAsync` اضافه شد تا `deal-get`، idهای distinct، عبور از `404`، فیلتر status، auth query string `apikey` و عدم تغییر cursor در مسیر manual/retry پوشش داده شود.
- بروزرسانی `appsettings.json` با endpointهای واقعی و حذف پیش‌فرض‌های فرضی.
- ابزار smoke فاز ۱۲ برای اجرای preflight/live verification اضافه شده است.

### Not Done Yet

- تست map کامل سفارش/معامله هنوز باید بعد از قطعی شدن نمونه‌های sandbox تکمیل شود.
- payload دقیق محصول دیدار و نام fieldهای required باید با response/request واقعی sandbox نهایی شود.
- mapping دقیق معامله/سفارش، مشتری، آدرس، line item، stage/status/marker و مبالغ باید با نمونه sandbox نهایی شود.
- مشخص نیست فیلتر نهایی سفارش باید بر اساس `Status`، stage کاریز، فیلد سفارشی یا marker دیگری باشد؛ `AllowedOrderStatuses` فعلا خالی و نیازمند تنظیم محیطی است.
- اجرای live با API key واقعی دیدار هنوز انجام نشده است.

### Spec Update

- `contracts.fa.md`: contract واقعی Didar API، auth، envelope، paging، product/deal mapping.
- `overview.fa.md`: نقش قطعی سرویس به عنوان جایگزین کامل integration رسمی دیدار-سپیدار.
- `acceptance.fa.md`: سناریوهای smoke برای Didar product search/save و deal/order fetch.
- `changelog.fa.md`: ثبت وضعیت alignment و کارهای باقی‌مانده verification.

### Done

- هیچ request دیدار بدون query string `apikey` ارسال نمی‌شود.
- هیچ parser دیدار به envelope فرضی `data/items` محدود نیست و `Response.List` را می‌خواند.
- paging دیدار با `From/Limit` و `TotalCount` انجام می‌شود.
- product lookup/create/update از endpointهای تنظیم‌پذیر دیدار اجرا می‌شود.
- source سفارش/معامله دیدار از مسیر deal تنظیم‌پذیر می‌آید.
- سرویس سفارش/فاکتور سپیدار را خودش ایجاد می‌کند و integration رسمی دیدار-سپیدار برای همان write path فعال نیست.
- sync سفارش در rerun داخلی duplicate سفارش/فاکتور سپیدار نمی‌سازد.

### Completion Criteria Still Open

- حداقل یک smoke read-only موفق برای product search و deal search با API key واقعی ثبت شود.
- در صورت مجاز بودن محیط، smoke کنترل‌شده product save/update روی محصول تستی اجرا و sanitize شود.
- نمونه‌های sanitize شده در `docs/specs/integration-samples/` مبنای بروزرسانی mapping در `contracts.fa.md` شوند.
- تست‌های unit حداقلی helperهای دیدار، parser/paging، مسیر `deal-get` سفارش و product gateway در repo اضافه شده‌اند و `DidarSyncService.Infrastructure.Didar.Tests` با ۱۱ تست pass شده است.

### Implementation Notes

- auth دیدار به helper مشترک `DidarApiRequestBuilder` منتقل شد و `apikey` به query string همه requestهای دیدار اضافه می‌شود.
- parser مشترک `DidarApiEnvelopeParser` برای envelopeهای `Response`، `Response.List` و `Response.TotalCount` اضافه شد.
- product lookup از search با `From`/`Limit`/`Criteria` استفاده می‌کند و product save/update روی endpointهای تنظیم‌پذیر جدید قرار گرفت.
- تست‌های `DidarProductGateway` مسیر search محصول، حالت بدون id، create product و update product را با fake `HttpClient` پوشش می‌دهند.
- تست `DidarOrderSource` مسیر fetch با id را با fake `HttpClient` پوشش می‌دهد تا retry/manual sync بدون جلو بردن cursor و بدون dispatch سفارش خارج از status مجاز باقی بماند.
- order source از `orders` فرضی به `DealSearchEndpoint` و paging `From`/`Limit` منتقل شد؛ mapping نهایی fieldهای deal/order باید با نمونه sandbox فاز ۱۲ تثبیت شود.
- build محلی `DidarSyncService.Api` و `Corevia.sln` با موفقیت انجام شد؛ warningهای موجود solution خارج از دامنه این فاز هستند.
- اجرای محلی `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` در 2026-05-31 موفق بود: ۱۱ تست pass، ۰ fail، ۰ skip.

## Correction Phase 12 - Live Sandbox Verification

Status: Product Write Live Smoke Executed - 2026-05-30; deal-get sample and order field mapping still pending

### Goal

اعتبارسنجی contract اصلاح‌شده با حساب واقعی/محیط sandbox و ثبت خروجی smoke.

### Deliverables

- گرفتن API key از پنل دیدار و ذخیره فقط در secret/env، نه در repo.
- اجرای smoke read-only برای product search و deal search.
- اجرای smoke کنترل‌شده create/update محصول تستی، فقط اگر در محیط مجاز باشد.
- اجرای smoke read-only برای خواندن معامله/فاکتور تستی.
- مستند کردن نمونه responseهای sanitize شده در `docs/specs/integration-samples/`.

### Spec Update

- `contracts.fa.md`: نمونه responseهای sanitize شده و mapping نهایی.
- `acceptance.fa.md`: معیارهای smoke.
- `changelog.fa.md`: ثبت نتیجه verification.

### Completion Criteria

- smoke read-only دیدار با API key واقعی برای product search و deal search موفق است.
- endpointهای write فقط روی داده تستی و با تایید محیط اجرا می‌شوند.
- smoke write محصول با `ProductCategoryId` معتبر موفق است.
- نمونه payload/response بدون secret در docs ثبت شده است.

### Current State

- smokeهای read-only `product-search` و `deal-search` با API key واقعی اجرا شدند و هر دو HTTP 200 برگشتند.
- `product-categories` با API key واقعی اجرا شد و category معتبر production برگشت.
- `product-save` با wrapper رسمی `Product`، `ProductCategoryId` معتبر و کد تستی `COREVIA-SMOKE-*` اجرا شد و HTTP 200 برگشت.
- `product-search` بعد از write، محصول ساخته‌شده را در `Response` آرایه‌ای برگرداند.
- فایل‌های `product-search.*.sanitized.json`، `product-categories.response.sanitized.json`، `product-save.*.sanitized.json`، `deal-search.*.sanitized.json` و `didar-smoke-summary.sanitized.json` با خروجی live بدون secret ثبت شده‌اند.
- نمونه live معامله مقدار `Response.TotalCount = 0` و `Response.List = []` برگرداند؛ بنابراین mapping fieldهای سفارش/مشتری/آدرس/line هنوز قطعی نیست.
- `deal-get` اجرا نشد چون `DIDAR_SMOKE_DEAL_ID` تنظیم نشده بود.
- فاز ۱۲ برای product endpointها و deal search انجام شده است، اما تا قبل از sample deal دارای داده و verification سپیدار، فاز ۱۰ آماده rollout محسوب نمی‌شود.

### Implementation Notes

- ابزار مستقل `DidarSyncService.Tools.DidarSmoke` برای اجرای smokeهای دیدار اضافه شد.
- ابزار فقط از env secret می‌خواند و هیچ API keyای را در repo یا خروجی sanitize شده ذخیره نمی‌کند.
- smokeهای read-only برای product search و deal search آماده‌اند.
- deal get با `DIDAR_SMOKE_DEAL_ID` اختیاری است.
- product save فقط با `DIDAR_SMOKE_ENABLE_WRITE=true` اجرا می‌شود.
- خروجی‌های sanitize شده در `docs/specs/integration-samples/` نوشته می‌شوند.
- preflight نبود envهای الزامی و خطاهای HTTP/network هم summary/response sanitize شده تولید می‌کنند تا اجرای فاز ۱۲ قابل audit باشد.
- build ابزار smoke با موفقیت انجام شد.
- preflight runner در محیط فعلی اجرا شد و به دلیل نبود `DIDAR_API_BASE_URL` و `DIDAR_API_KEY` با exit code `2` متوقف شد.
- summary sanitize شده preflight در `docs/specs/integration-samples/didar-smoke-summary.sanitized.json` ثبت شد.
- اجرای زنده read-only در 2026-05-30 با credential موجود در env انجام شد.
- runner .NET در محیط محلی قبل از ارسال request با خطای `System.Net.CookieContainer` شکست خورد؛ برای تکمیل verification read-only از curl با فایل config موقت استفاده شد و فایل‌های موقت حاوی credential پاک شدند.
- اجرای زنده write محصول در 2026-05-30 با `api/product/categories` و `api/product/save` انجام شد.
- کلیدهای Consul `didar-api/product-categories-endpoint` و `didar-api/default-product-category-id` provision و read-back شدند.
