[English](./changelog.md) | [فارسی](./changelog.fa.md)

# تغییرات مشخصات سرویس کاتالوگ

## 0.9.37 (2026-10-27)
- **خواندن یک محصول با کد دیگر کل کاتالوگ را بارگذاری نمی‌کند (SepidarDB).** `GET /v1/api/Product?code=...` همهٔ آیتم‌ها، همهٔ سندهای قیمت و همهٔ ردیف‌های موجودی را می‌خواند، همهٔ محصولات را در حافظه می‌ساخت و بعد فیلتر می‌کرد (حدود ۲٫۲ ثانیه برای ۲۸۵۰ محصول و خطی با اندازهٔ کاتالوگ؛ با ده‌ها هزار محصول هر رویداد تغییر بسیار طولانی‌تر می‌شد). حالا `IItemRepository.FindByCodeAsync` و `IPriceRepository.GetForItemsAsync` (متدهای پیش‌فرض اینترفیس؛ پس provider ‏REST بدون تغییر است) فقط آیتم‌هایی را که کدشان شامل مقدار است، همراه با موجودی، مقدار منبع موجودی تنظیم‌شده و قیمت‌هایشان با چند پرس‌وجوی ایندکس‌دار می‌خوانند. اگر جستجو چیزی نیابد، بیش از ۲۵ آیتم بیابد یا provider متدهای هدفمند را نداشته باشد، همان خواندن کامل قبلی استفاده می‌شود تا قواعد تطبیق نرمال‌شده معتبر بمانند. تست اضافه شد. نسخهٔ انتشار CatalogService به `1.2.47` رسید.

## 0.9.36 (2026-10-27)
- **فهرست صفحه‌بندی‌شدهٔ محصولات برای SepidarDB حالا فیلتر `code` را اعمال می‌کند.** `DirectProductRepository` فقط `maxPrice` و `saleTypeIds` را اعمال می‌کرد؛ درخواستی مثل `GET /v1/api/Product?code=17100043` صفحهٔ اول کل کاتالوگ را برمی‌گرداند (`totalCount` برابر ۲۸۵۰ و کدها از 10100007). corevia-sync محصول تغییرکرده را همین‌طور می‌خواند (`CatalogProductProvider.GetProductAsync` کد دقیق را از صفحه برمی‌دارد)؛ پس محصول را نمی‌یافت، آن را «غایب» می‌پنداشت و هر رویداد بلادرنگ تغییر محصول را دور می‌ریخت: تغییر قیمت، موجودی و عنوان فقط با دستهٔ بعدی به ووکامرس می‌رسید. فیلتر حالا محصولاتی را نگه می‌دارد که کد نرمال‌شده‌شان شامل مقدار نرمال‌شده باشد (همان قاعدهٔ repository کش‌دار). سایر فیلترها بدون تغییر. نسخهٔ انتشار CatalogService به `1.2.46` رسید.

## 0.9.35 (2026-10-26)
- handler تغییرات Change Tracking جدول `ItemStockSummary` اکنون برای هر تغییر موجودی، از جمله تمام شدن موجودی (مقدار ۰)، رویداد `CatalogProductChangedIntegrationEvent` را منتشر می‌کند، برای هر محصول یک بار در هر دستهٔ تغییرات. قبلاً فقط `CatalogProductBecameAvailable` و فقط برای مقدار مثبت منتشر می‌شد و سینک فقط رویداد product-changed را مصرف می‌کند؛ پس تغییر موجودی (پرتکرارترین تغییر واقعی) تا دسته‌ای بعدی به ووکامرس نمی‌رسید. `CatalogProductBecameAvailable` تغییری نکرده است.
- **رویدادهای پایدار تغییر محصول.** با تنظیم مشتری `CT:Outbox:Enabled` (در Consul: `ct/outbox/enabled`، پیش‌فرض `false`) handlerهای Change Tracking دیگر `CatalogProductChangedIntegrationEvent` را مستقیم به broker نمی‌فرستند: برای هر محصول یک ردیف ادغام‌شده در دیتابیس مشترک CoreviaShared می‌نویسند (`CatalogOutbox.ProductChange`، در اولین استفاده با کلیدهای secret ‏`COREVIA_SHARED_SQLSERVER_*` ساخته می‌شود و در نبود آن‌ها از میزبان و اعتبار SQL اصلی استفاده می‌کند) و `ProductChangeOutboxPublisherHostedService` آن را با retry و backoff (۲ ثانیه تا ۵ دقیقه) تحویل می‌دهد؛ ردیف فقط بعد از پذیرش رویداد توسط broker حذف می‌شود. خطای دیتابیس هنگام ثبت از حلقهٔ handler خارج می‌شود تا موقعیت Change Tracking از تغییر ثبت‌نشده جلوتر نرود. بدون این تنظیم همان انتشار مستقیم قبلی حفظ می‌شود.
- **تشخیص فاصلهٔ feed (فقط گزارش).** یک decorator روی reader کیت Change Tracking زمان آخرین poll هر نوع موجودیت را در `CatalogOutbox.PollState` نگه می‌دارد؛ اگر poller بیشتر از `CT:RetentionMinutes` به‌علاوهٔ ۱۵ ثانیه متوقف یا کند بوده باشد (restart، استقرار، قطعی دیتابیس) یک هشدار لاگ می‌شود. چیزی راه نمی‌افتد: دسته‌ای زمان‌بندی‌شدهٔ مصرف‌کننده‌ها شبکهٔ اطمینان است و فقط طبق زمان‌بندی و به‌عنوان بارگذاری اولیه اجرا می‌شود.
- **موجودی در جدول سفارشی.** وقتی `ServiceProvider:SepidarDb:StockSourceField` تنظیم شده باشد (ایتی‌پاژ: `INV.ItemPropertyAmount.PropertyAmount7`)، همان جدول با تغییر موجودی عوض می‌شود؛ پس به‌عنوان نوع موجودیت `StockSource` رصد می‌شود (کلید اصلی `<Table>ID` مگر با `CT:StockSource:PrimaryKey` عوض شود؛ ستون کالا از `StockSourceItemIdColumn`)؛ `CT:EntityTypes:StockSource=false` انصراف است. قبلاً مشتری با جدول موجودی سفارشی برای هیچ تغییر موجودی رویدادی نداشت چون فقط `INV.ItemStockSummary` رصد می‌شد. این کار باعث می‌شود سرویس Change Tracking را روی آن جدول دیتابیس حسابداری فعال کند، همان‌طور که برای `INV.Item` و `INV.ItemStockSummary` از قبل انجام می‌دهد.
- **تغییر قیمت (اختیاری).** `CT:EntityTypes:PriceNoteItem` (پیش‌فرض `false`) جدول `SLS.PriceNoteItem` را رصد می‌کند و محصول هر ردیف قیمت تغییرکرده را اعلام می‌کند. روشن کردنش باعث می‌شود Change Tracking روی آن جدول فعال شود؛ پس mapping فقط وقتی ثبت می‌شود که تنظیم صریحاً `true` باشد (کیت نوع موجودیت پیکربندی‌نشده را فعال حساب می‌کند). تغییر عنوان از طریق `INV.Item` رصد می‌شود.
- پروژهٔ تست Catalog (stub قدیمی مخزن، آرگومان‌های کوئری و `using Xunit` گم‌شده) اصلاح و برای handler تست اضافه شد. نسخهٔ انتشار CatalogService به `1.2.45` رسید.

## 0.9.34 (2026-10-24)

- کلید `ProductMedia:Enabled` اضافه شد (Consul: `product-media/enabled`، پیش‌فرض `true`). وقتی `false` باشد، `ProductMediaResolver`، handlerهای Change Tracking، لیست محصولات و warmup تصاویر هرگز MinIO را صدا نمی‌زنند و فهرست رسانهٔ همهٔ محصولات خالی است. میزبان پیش‌فرض MinIO (`http://minio:9000`) برای مشتریانی که انبار تصویر ندارند وجود ندارد؛ هر صفحهٔ لیست محصول برای هر محصول تا ۱۵ ثانیه منتظر می‌ماند و خطاها cache نمی‌شدند، پس خواندن محصول که snapshot سینک به آن وابسته است کند بود و هر چند دقیقه حدود ۱۴۰۰ هشدار «Failed to resolve product images» ثبت می‌شد.
- نسخهٔ انتشار CatalogService به `1.2.44` رسید.

## ۰.۹.۳۳ (۲۰۲۶-۱۰-۰۶)

- مسیر خواندن موجودی سفارشی SepidarDB قابل کامپایل شد؛ تنظیم فیلد، جدول و ستون شناسه مستقیماً از گزینه‌های پیکربندی‌شده اعتبارسنجی و مقداردهی می‌شوند.
- رفتار منبع موجودی اختیاری مستند شد: فقط مقدار عددی معتبر (از جمله صفر) معتبر است؛ اگر رکورد کالا یا مقدار قابل‌تبدیل وجود نداشته باشد، کالا برای همگام‌سازی قیمت و موجودی نامعتبر علامت می‌خورد تا مقادیر فعلی ووکامرس دست‌نخورده بمانند. وقتی این قابلیت تنظیم نشده باشد، رفتار تاریخی محاسبه موجودی حفظ می‌شود.
- نسخهٔ انتشار CatalogService به `1.2.43` افزایش یافت.

## ۰.۹.۳۲ (۲۰۲۶-۰۹-۳۰)

- **یه override مخصوص مشتری برای منبع مقدار موجودی اضافه شد: `SepidarDb:StockSourceField`.** یه قاعده‌ی عمومی برای خوندن موجودی کالا، نه یه شاخه‌ی مخصوص هر مشتری: وقتی تنظیم نشده باشه (پیش‌فرض)، رفتار عوض نمی‌شه (موجودی از `FMK.ItemStockSummary`/دفاتر رسید و حواله‌ی `INV` محاسبه می‌شه، دقیقاً مثل قبل). وقتی روی اسم یه ستون از `FMK.Item` تنظیم بشه (یه فیلد عمومی/تعریف‌شده‌ی مشتری سپیدار، مثلاً `PropertyAmount7` مخصوص یه مشتری)، مقدار خام همون ستون عیناً خونده و به‌عنوان `TotalInventory` کالا استفاده می‌شه — همه‌جا که `SepidarDbItemRepository` موجودی رو resolve می‌کنه (`GetAllAsync`، `GetPagedAsync`، `GetByIdAsync`، `GetByCodeAsync`، و خوندن بعد از نوشتن در `CreateAsync`/`UpdateAsync`). فقط روی provider `SepidarDB` (`SepidarDbItemRepository`) اثر داره - `TotalInventory` سمت `SepidarRest` مستقیم از پاسخ REST خودِ سپیدار می‌آد و بی‌تأثیره. اسم فیلد کانفیگ‌شده موقع استارت با الگوی `^[A-Za-z_][A-Za-z0-9_]*$` اعتبارسنجی می‌شه (با خطای صریح fail می‌کنه، نه بی‌صدا) قبل از این‌که توی SQL خام که می‌خوندش قرار بگیره، چون این یه شناسه‌ی ستونه و نمی‌شه به‌عنوان پارامتر کوئری پاسش داد.
- **یه باگ واقعی توی wiring کانفیگ پیدا و رفع شد وقتی روی موردِ بالا کار می‌کردم**: `SepidarDbOptions` (`CommandTimeoutSeconds`، و حالا `StockSourceField`) از بخش Consul با اسم `SepidarDb` (ریشه) خونده می‌شد، ولی قرارداد واقعی مشتری‌ها - و خودِ قرارداد `appsettings.example.json` همین فایل - این کلیدها رو زیر `ServiceProvider:SepidarDb` می‌گذاره (هماهنگ با `SepidarDbRetryOptions` که از قبل درست از همون‌جا می‌خوند). مقدار کانفیگ‌شده‌ی ItPaj (`service-provider/sepidar-db/command-timeout-seconds: 300`) هیچ‌وقت واقعاً اعمال نمی‌شد؛ کد همیشه به پیش‌فرض ۳۰ ثانیه برمی‌گشت. با bind کردن هر دو بخش رفع شد (اول ریشه، بعد `ServiceProvider:SepidarDb` رویش override می‌کنه)، پس هم پروفایل‌های قبلی که از مسیر ریشه استفاده می‌کردن سالم می‌مونن، هم قرارداد واقعی/مستندشده الان واقعاً اثر می‌کنه.
- نسخه‌ی انتشار CatalogService به `1.2.41` رسید.

## ۰.۹.۳۱ (۲۰۲۶-۰۹-۱۸)

- فیلتر «نوع پرداخت» فروشگاه به‌صورت کامل پیاده‌سازی شد و شکاف مستندشده در [nikplus-sepidar-integration-incident-roadmap.fa.md](../../../docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.fa.md) (فاز ۱۵ / `DEC-N013`) بین دو ریپو بسته شد.
- `GET v1/api/Product` اکنون پارامتر اختیاری `saleTypeIds` (لیست `Guid`، قابل تکرار) را می‌پذیرد. محصولی نمایش داده می‌شود که حداقل یکی از ردیف‌های `Prices[]` آن با یکی از `SaleTypeId`های درخواستی مطابقت داشته باشد. `ProductFilter`، `GetProductsPagedQuery` و هر دو پیاده‌سازی `IProductRepository` (`CachedProductRepository` — مسیر فعال SepidarRest/پروداکشن — و `DirectProductRepository` — مسیر SepidarDB) به‌روزرسانی شدند. عدم ارسال پارامتر، مثل قبل همهٔ محصولات را برمی‌گرداند.
- `GET v1/api/SaleType` اکنون `[AllowAnonymous]` است (قبلاً `[Authorize(Policy = "CatalogReadAccess")]` بود). فروشگاه پیش از لاگین کاربر به لیست واقعی نوع‌های فروش ثبت‌شده (نقدی / یک‌ماهه) برای ساخت گزینه‌های این فیلتر نیاز دارد؛ عنوان نوع فروش داده‌ی حساس/مشتری نیست. باقی `SaleTypeController` (ایجاد/ویرایش/حذف، خواندن تک‌آیتم) همچنان پشت پالیسی باقی می‌ماند.
- یک باگ خاموش هنگام کار روی این بخش پیدا و رفع شد: `DirectProductRepository.BuildProduct` مقدار `ProductPrice.SaleType` را `string.Empty` می‌گذاشت (`// TODO: باید از SaleType repository بگیریم`). این مسیر امروز در پروداکشن فعال نیست (`DefaultProvider` روی `SepidarRest` است که از `CachedProductRepository`/`CatalogDataCache` استفاده می‌کند — که از قبل درست بود)، اما همین باگِ برچسب خالی، روزی که `SepidarDB` انتخاب شود، دوباره رخ می‌داد. رفع شد با تزریق `ISaleTypeRepository` و resolve کردن عنوان‌ها دقیقاً به همان روشی که `CatalogDataCache.FetchProductsAsync` از قبل انجام می‌دهد.
- نسخهٔ انتشار CatalogService به `1.2.40` افزایش یافت.

## ۰.۹.۳۰ (۲۰۲۶-۰۹-۱۷)

- پیشگیرانه: تمپلیت `RABBITMQ_HOST`/`RABBITMQ_PORT`/`RABBITMQ_USERNAME`/`RABBITMQ_PASSWORD` به `.env` اضافه شد. این سرویس `EventBus:Enabled=true` دارد (فقط `ConsumerEnabled=false`) اما همین باگ عدم تعریف `RABBITMQ_HOST` (کشف‌شده روی InvoiceService؛ جزئیات در [nikplus-sepidar-integration-incident-roadmap.fa.md](../../../docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.fa.md)) در مسیر publish رویداد هم وجود داشت.
- **نکته باز:** مقدار واقعی `RABBITMQ_PASSWORD` باید در Vault (`nikplus/online-shop/prd/catalog-service`) ثبت شود؛ این نوشتن به‌درستی توسط سیاست ایمنی عامل مسدود شد و نیاز به تأیید/اجرای اپراتور دارد.
- نسخهٔ انتشار CatalogService به `1.2.39` افزایش یافت.

## ۰.۹.۲۹ (۲۰۲۶-۰۹-۱۷)

- باگ کرش‌لوپ production رفع شد: فراخوانی `AddCatalogCT` (Corevia Kit Change Tracking) از خارج شرط انتخاب provider به داخل شاخه `SepidarDB` منتقل شد. قبلاً این BackgroundService صرف‌نظر از provider همیشه فعال می‌شد؛ روی `srv-nikplus-155` که از `SepidarRest` استفاده می‌کند و SQL Server مخصوص CT ندارد، با `SqlException` کرش می‌کرد و چون `HostOptions.BackgroundServiceExceptionBehavior = StopHost` است، کل پروسه می‌مرد (RestartCount مشاهده‌شده: ۱۲۲۰+).
- جزئیات ریشه‌یابی و evidence تولید در [nikplus-sepidar-integration-incident-roadmap.fa.md](../../../docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.fa.md) ثبت شده است.
- نسخهٔ انتشار CatalogService به `1.2.38` افزایش یافت.

## ۰.۹.۲۸ (۲۰۲۶-۰۹-۱۶)

- خط لوله CDC کاتالوگ برای `INV.Item` و `INV.ItemStockSummary` با خط لوله مستقل Corevia Kit Change Tracking جایگزین شد.
- CT فقط tracking لازم دیتابیس/جدول را خودکار فعال می‌کند، retention یک‌دقیقه‌ای با auto-cleanup دارد و هرگز CDC capture instance یا SQL Agent job نمی‌سازد.
- نوع ایونت‌های Catalog با مقدار فعلی رکورد حفظ شد. تغییر فعلی مثبت `ItemStockSummary` سیگنال موجودی را منتشر می‌کند، چون CT عمداً تصویر قبل را ندارد.
- نسخهٔ انتشار CatalogService به `1.2.35` افزایش یافت.

## ۰.۹.۲۷ (۲۰۲۶-۰۹-۱۶)

- بستهٔ immutable ویندوز با نسخهٔ `1.2.34` دوباره منتشر می‌شود؛ آرشیو منتشرشده با برچسب `1.2.33` با وجود نام بسته، فایل اجرایی قدیمی `1.2.32` را داشت. رفتار Catalog تغییری نکرده است.
- متادیتای انتشار CatalogService به `1.2.34` افزایش یافت تا نسخهٔ باینری نصب‌شده و بستهٔ منتشرشده قابل راستی‌آزمایی بمانند.

## ۰.۹.۲۶ (۲۰۲۶-۰۹-۱۰)

- مقدار `BrokerSellable` برای کالاهای کاتالوگ تکمیل شد تا broker کالاهای affected را اشتباهاً خارج از scope تشخیص ندهد.
- نسخهٔ انتشار CatalogService به `1.2.33` افزایش یافت.

## 0.9.25 (2026-09-10)

- اصلاح `SepidarDbPriceRepository.GetAllAsync`: fallback قیمت فروش از `INV.InventoryReceiptItem` کاملاً حذف شد (به ورودی برگردانده‌شده‌ی `0.9.13` در پایین مراجعه کنید) — رسید خرید انبار قیمتی است که فروشگاه به تامین‌کننده پرداخت کرده، نه قیمت فروش به مشتری. حالا تنها منبع قیمت فروش، `SLS.PriceNoteItem` است.
- فیلتر سال مالی همین متد هم اصلاح شد: یک رکورد قیمت دیگر لازم نیست دقیقاً در سال مالی جاری ثبت شده باشد — تا وقتی رکورد جدیدتری جایگزینش نشود، همچنان قیمت جاری کالا محسوب می‌شود (این رفتار با رفتار واقعی حسابداری خودِ سپیدار هم تایید شد). فقط رکوردی که تاریخش بعد از پایان سال مالی جاری باشد (هنوز اجرا نشده) کنار گذاشته می‌شود؛ محدودیت پایینی وجود ندارد.
- به‌صورت زنده روی SKU های ۲۰۴۹۱۳۷۶/۸۶/۹۶/۴۰۶ پیدا شد: ترکیب این دو باگ باعث شد یه کالای با قیمت واقعی و درست (۳۲,۰۰۰,۰۰۰ ریال، ثبت‌شده در سال مالی ۱۴۰۴) تقریباً با نصف قیمتش (۱۵,۷۰۰,۰۰۰ ریال، همون قیمت رسید خریدش) به فروش برسه، چون رکورد قیمت واقعی‌اش توسط فیلتر سخت‌گیرانهٔ سال مالی کنار گذاشته می‌شد.
- دو باگ کامپایل از قبل موجود روی `develop` هم اصلاح شد (بی‌ربط به موارد بالا، حین تایید build همین فیکس پیدا شدن): شاخهٔ غیر-live متد `CheckoutValidateQueryHandler.LoadValidationDataAsync` بدون پاس‌دادن آرگومان اجباری `applyCurrentFiscalYear` به `IItemRepository.GetAllAsync`/`IPriceRepository.GetAllAsync` صدا زده می‌شد، و `CatalogService.Api.csproj` پکیج `Microsoft.Extensions.Hosting.WindowsServices` رو نداشت که فراخوانی `UseWindowsService()` توی `Program.cs` بهش نیاز داره (دقیقاً همون نوع مشکلی که فیکس `0.4.20` سرویس InvoiceService رفعش کرد).
- نسخهٔ انتشار CatalogService به `1.2.32` افزایش یافت.

## 1.2.28 (2026-08-25)

## 0.9.24 (2026-09-06)
- خواندن کش محصولات اکنون منابع مستقل سپیدار را هم‌زمان دریافت می‌کند و درخواست‌های هم‌زمان هنگام خالی بودن کش برای هر منبع از یک دریافت مشترک استفاده می‌کنند.
- timeout پیش‌فرض کلاینت سپیدار به ۱۲۰ ثانیه افزایش یافت.
- نسخهٔ انتشار CatalogService به `1.2.31` افزایش یافت.

## 0.9.23 (2026-09-05)
- timeout کلاینت احراز هویت‌شدهٔ کاتالوگ برای سپیدار از ۳۰ به ۶۰ ثانیه افزایش یافت تا فید کند کالا زودتر قطع نشود.
- نسخهٔ انتشار CatalogService به `1.2.30` افزایش یافت.

## 0.9.22 (2026-09-01)
- خواندن صفحه‌بندی‌شدهٔ محصولات حالا هنگام cache miss، media محصول را resolve می‌کند تا تصاویر معتبر MinIO تا زمان باز شدن جزئیات یا warmup پس‌زمینه از کارت محصولات پنهان نمانند.
- تست regression برای resolve رسانه در `GetProductsPagedQueryHandler` اضافه شد.
- نسخهٔ انتشار CatalogService به `1.2.29` افزایش یافت.

## 0.9.21 (2026-07-30)
- timeout عمومی کلاینت سپیدار به ۳۰ ثانیه بازگردانده شد تا cache سرد و refresh کامل فهرست‌ها فرصت تکمیل داشته باشند.
- مرز مستقل و Consul-backed با نام `CheckoutValidation:LiveTimeoutSeconds` اضافه شد تا فقط خواندن زنده checkout پس از دو ثانیه به snapshot سالم برگردد.
- نسخهٔ CatalogService به `1.2.26` افزایش یافت.

## 0.9.20 (2026-07-30)
- مقدار Consul-backed مربوط به `Sepidar:TimeoutSeconds` روی HttpClient احراز هویت‌شده سپیدار اعمال شد و دیگر timeout پیش‌فرض فریم‌ورک استفاده نمی‌شود.
- اعتبارسنجی checkout ابتدا خواندن زنده سپیدار را انجام می‌دهد و هنگام توقف provider به snapshot محدود CDC/cache برمی‌گردد تا پاسخ `503` وابسته به retry حذف شود.
- cache قیمت و انبار اکنون snapshot محدود آخرین دادهٔ سالم را نگه می‌دارند تا با انقضای cache اصلی هنگام اختلال سپیدار، fallback از دسترس خارج نشود.
- نسخه CatalogService به `1.2.25` افزایش یافت.

## 0.9.19 (2026-07-30)
- محصولات زیر `ProductVisibility:MinimumStock` در خروجی لیست/شناسه/کد باقی می‌مانند و بعد از محصولات موجود مرتب می‌شوند.
- اعتبارسنجی زنده checkout موجودی کمتر از آستانه تنظیم‌شده را ناموجود محسوب می‌کند تا محصول کم‌موجودی از سبد قدیمی نیز قابل خرید نباشد.
- نسخهٔ انتشار CatalogService به `1.2.24` افزایش یافت.

## 0.9.18 (2026-07-30)
- کانتینر CatalogService به شبکهٔ خارجی Docker با نام `infra` متصل شد تا endpoint داخلی فهرست objectهای MinIO با آدرس `http://minio:9000` در کنار کانتینر MinIO resolve شود.
- کشف تصاویر محصول با نام فایل دلخواه بدون تغییر مسیر عمومی تحویل تصویر در nginx یعنی `/minio/` دوباره برقرار شد.
- نسخهٔ انتشار CatalogService به `1.2.23` افزایش یافت.

## 0.9.17 (2026-07-30)
- resolve تصاویر محصول حالا همهٔ objectهای تصویری پشتیبانی‌شده زیر prefix کد محصول را بدون وابستگی به نام فایل بارگذاری می‌کند، نام‌های خاص را URL-encode می‌کند و برای کنار زدن لیست قدیمی تصاویر و cache مرورگر، key کش و URL عمومی را version می‌کند.
- نسخهٔ انتشار CatalogService به `1.2.22` افزایش یافت.

## 0.9.16 (2026-07-28)

- قانون موقت نمایش فروشگاه اضافه شد: فقط محصولاتی با موجودی حداقل `5` در Query صفحه‌بندی و دریافت محصول با شناسه/کد نمایش داده می‌شوند.
- حداقل موجودی از کلید Consul `product-visibility/minimum-stock` در مسیر CatalogService خوانده می‌شود و مقدار پیش‌فرض محلی آن `5` است.
- نسخهٔ انتشار CatalogService به `1.2.21` افزایش یافت.

## 0.9.15 (2026-07-22)

- عمر fallback در سطح کد برای موجودی و snapshotهای کاتالوگ به پنج دقیقه کاهش یافت تا در صورت در دسترس نبودن تنظیمات مرکزی نیز تازگی داده حفظ شود.
- نسخهٔ انتشار CatalogService به `1.2.20` افزایش یافت.

## 0.9.14 (2026-07-22)

- فاصلهٔ به‌روزرسانی موجودی و snapshot لیست کاتالوگ در محیط production به پنج دقیقه کاهش یافت تا تغییرات موجودی سپیدار سریع‌تر در فروشگاه دیده شود.
- نسخهٔ انتشار CatalogService به `1.2.19` افزایش یافت.

## 0.9.13 (2026-07-21)

- endpoint موجود `POST /v1/api/Catalog/CheckoutValidate` به مسیر authoritative و بدون کش برای اعتبارسنجی از SepidarGateway ارتقا یافت.
- اعتبارسنجی checkout حالا نوع فروش/واحد را دریافت می‌کند و قیمت، مالیات، ارز، موجودی نهایی و انبار مورد استفادهٔ BasketService را برمی‌گرداند.
- نسخهٔ انتشار CatalogService به `1.2.18` افزایش یافت.

## 0.9.12 (2026-07-21)

- read-model بدون صفحه‌بندی سپیدار با حدود ۷٬۰۰۰ کالا بهینه شد: refresh کالا و محصول مشتق‌شده به‌جای هر یک دقیقه، هر پنج دقیقه انجام می‌شود.
- عمر fallback snapshot کالا/محصول از شصت دقیقه به پانزده دقیقه کاهش یافت؛ snapshot فقط برای نمایش فروشگاه است و نباید مجوز checkout بدهد.
- نسخهٔ انتشار CatalogService به `1.2.17` افزایش یافت.

## 0.9.11 (2026-07-06)

- راه‌اندازی Change Tracking روی SQL Server Express با خواندن وضعیت دیتابیس از `sys.change_tracking_databases` اصلاح شد و Catalog دیگر به‌دلیل Query ستون نامعتبر `is_change_tracking_on` متوقف نمی‌شود.

## 1.2.14 (2026-05-14)

- زیرساخت مقاومت SepidarDB برای شکست‌های موقت اتصال به پایگاه‌داده اضافه شد:
  - هنگام راه‌اندازی سرویس با `ServiceProvider:DefaultProvider=SepidarDB`، تا زمان دسترسی‌پذیری SQL Server صبر می‌شود.
  - تمام عملیات repository (Item، Unit، Currency، SaleType، Stock، Price) در صورت عدم دسترسی‌پذیری DB بی‌نهایت تلاش مجدد می‌کنند با تاخیر قابل تنظیم (پیش‌فرض 5 ثانیه).
  - تلاش‌های retry به‌صورت انتخابی ثبت می‌شوند (پیش‌فرض `LogEveryAttempts` برابر 5) تا پراکندگی لاگ‌ها جلوگیری شود و هم‌زمان مراقبت‌پذیری حفظ شود.
  - گزینه‌های تنظیمات: `SepidarDb:Retry:RetryDelaySeconds` و `SepidarDb:Retry:LogEveryAttempts` در فایل appsettings.json.
- این تغییر اطمینان می‌دهد عملیات کاتالوگ بعد از قطعی‌های موقت DB به‌صورت خودکار بدون نیاز به راه‌اندازی مجدد سرویس ادامه یابند.

## 0.9.13 (2026-05-13)

- **بازگردانده‌شده در ۲۰۲۶-۰۹-۱۰** (به ورودی `0.9.25` در بالا مراجعه کنید) — دو خطی که این متن جایگزینش شده بود، استفاده از `INV.InventoryReceiptItem` (قیمت خرید از تامین‌کننده) به‌عنوان کاندید قیمت فروش رو توضیح می‌داد. این اشتباهه: این قیمت فروش به مشتری نیست، و هر وقت رکورد واقعی `SLS.PriceNoteItem` خارج از یه فیلتر سال مالی (که خودش هم اصلاح شده) می‌افتاد، به‌جاش بی‌صدا جایگزینش می‌شد. این رفتار دیگه نباید برگردونده بشه.

## 0.9.12 (2026-05-12)

- فیلترهای ضمنی نمایش محصول (`IsActive`، `IsSellable`، `ItemType`) از کوئری‌های محصول حذف شد تا کل کاتالوگ برای مصرف‌کننده برگردد.
- کالاهای بدون رکورد قیمت اکنون با `Prices` خالی و `MinPrice`/`MaxPrice` برابر `null` برگردانده می‌شوند.

## 0.9.11 (2026-05-12)

- در حالت `SepidarDB`، حل قیمت محصول اکنون همیشه قیمت‌های فروش تجمیعی از `SLS.InvoiceItem` (به‌ازای هر کالا `MAX(Fee)` با شرط `Fee > 0`) را در کنار رکوردهای موجود `PriceNoteItem` لحاظ می‌کند.
- با این تغییر، فیلدهای `ProductDto.ConsumerFee` و `Prices` هر زمان کالا رکورد فروش معتبر داشته باشد، کاندید قیمت فروش معتبر برمی‌گردانند و هم‌ترازی با منطق قیمت فروش در WooSync حفظ می‌شود.

## 0.9.10 (2026-05-09)

- در حالت `SepidarDB`، رفتار اختیاری `stockId` برای `GET /v1/api/Product` و `GET /v1/api/Product/ByCode/{code}` اضافه شد:
  - با ارسال `stockId` فقط موجودی همان انبار برگردانده می‌شود.
  - بدون `stockId` جمع موجودی همه انبارها برگردانده می‌شود.

## 0.9.9 (2026-04-22)

- wiring مربوط به DI در `CatalogService.Infrastructure.SepidarRest` اصلاح شد و با import کردن namespace اشتراکی `ServiceDiscoveryExtension`، متد `ResolveBaseUrlOrThrow(...)` در publish/build به‌درستی resolve می‌شود.
- نسخه انتشار CatalogService برای هم‌راستایی با release tracking در هر دو محل `CatalogService.Api.csproj` و کلید نسخه واقعی `.env` به `1.2.10` bump شد.

## 0.9.8 (2026-04-14)

- provisioning عملیاتی CatalogService در محیط runtime انجام شد:
  - خواندن Consul KV برای `nikplus/online-shop/prd/catalog-service` با `200` تایید شد.
  - خواندن Vault برای `kv/data/nikplus/online-shop/prd/catalog-service` با `200` تایید شد.
  - registration سرویس در discovery با وضعیت `passing` تایید شد.
  - شناسه‌های canonical تایید شد:
    - `ServiceID=nikplus-prd-online-shop-catalog-service-5267`
    - `CheckID=service:nikplus-prd-online-shop-catalog-service-5267`
    - `Check.Name=catalog-service-health`
- کلید `product-media-public-base-url` از Consul app-config حذف شد تا کلیدهای `base-url` زیر prefix کاتالوگ صفر شود.

## 0.9.7 (2026-04-14)

- هم‌راستاسازی migration runtime سرویس CatalogService با حاکمیت providerهای متمرکز آغاز شد:
  - `.env` ریپو به کلیدهای bootstrap/provider به‌همراه URLهای fallback سازگاری پاک‌سازی شد.
  - defaultهای `ServiceDiscovery:Services` برای `Sepidar` و `Identity` به appsettings اضافه شد.
  - job مربوط به `deploy:catalog-service` در CI به‌روزرسانی شد تا shared provider keyها را inject کند و suffixهای `.../catalog-service` برای Consul/Vault را مشتق کند.
- چک‌لیست runtime migration اختصاصی CatalogService اضافه شد:
  - `CatalogService/docs/RUNTIME_MIGRATION_CHECKLIST.md`
  - `CatalogService/docs/RUNTIME_MIGRATION_CHECKLIST.fa.md`

## 0.9.6 (2026-04-12)

- بوت‌استرپ `Program.cs` به `ConfigLoaderExtension` مهاجرت شد تا مقادیر متمرکز Consul/Vault قبل از bind گزینه‌ها بارگذاری شوند.
- قرارداد discovery-first برای resolve وابستگی‌های downstream حفظ شد و base-url مستقیم فقط fallback زمان اختلال provider/discovery است.

## 0.9.5 (2026-04-07)

- کلیدهای موجود CDC در فایل `.env` برای پروفایل اجرای محلی فعال شدند:
  - `CDC__Enabled=true`
  - `CDC__AutoEnableCDC=true`
- مدل تنظیمات بدون افزودن سکشن جدید CDC حفظ شد.
- reader واقعی CDC برای SQL Server در `CDCExtension` اضافه شد و در صورت وجود تنظیمات اتصال SQL Server به‌صورت خودکار wire می‌شود.

## 0.9.4 (2026-04-07)

- رجیستریشن CDC برای انتشار ایونت‌های یکپارچه‌سازی مستقل از پروایدر شد و اکنون در هر دو حالت `SepidarRest` و `SepidarDB` فعال است.
- قاعده ایزولیشن پروایدر حفظ شد: CDC ایونت‌های کاتالوگ را از طریق EventBus منتشر می‌کند و وابستگی مستقیم به سرویس اعلان خارجی ندارد.

## 0.9.3 (2026-04-06)

- فیلد اختیاری `ImageUrl` به payload ایونت‌های CDC (`CatalogProductCreatedIntegrationEvent` و `CatalogProductBecameAvailableIntegrationEvent`) اضافه شد.
- هندلر CDC کاتالوگ اکنون اولین تصویر محصول را از MinIO (ابتدا cache و سپس resolve مستقیم) استخراج کرده و همراه ایونت منتشر می‌کند.

## 0.9.2 (2026-04-05)

- افزودن صدور توکن احراز هویت ایونت در EventBus با قرارداد قابل‌جایگزینی `IEventAuthTokenProvider`.
- انتقال منطق دریافت توکن OIDC به `ServiceAuthExtension` در لایه shared؛ CatalogService فقط wiring انجام می‌دهد.

## 0.9.1 (2026-04-05)

- انتقال قرارداد ایونت‌های یکپارچه‌سازی به DLL متعلق به کاتالوگ در مسیر `CatalogService/CatalogService.Contracts`.
- حذف وابستگی به پروژه اشتراکی `CatalogEvents` با حفظ قرارداد انتشار ایونت.

## 0.9.0 (2026-04-05)

- افزودن ایونت‌های یکپارچه‌سازی مبتنی بر CDC روی EventBus (RabbitMQ) برای «ایجاد محصول» و «موجود شدن محصول».
- اعمال مرزبندی معماری: CatalogService وابستگی مستقیم به پروایدرهای اعلان خارجی ندارد.

## 0.8.0 (2026-02-25)

- اصلاح job پس‌زمینه گزارش اکسل کالاهای بدون تصویر تا `IMediator` را از scoped provider بگیرد و خطای DI در root provider رخ ندهد.
- افزودن `MINIO_INTERNAL_BASE_URL` به قرارداد env اجرا برای پایداری resolve داخلی تصاویر هنگام تولید گزارش.

## 0.7.0 (2026-02-24)

- تبدیل `GET /v1/api/Product/WithoutImageExcel` به جریان async مبتنی بر `trackId` اختیاری.
- افزودن اندپوینت دانلود گزارش: `GET /v1/api/Product/WithoutImageExcel/Download/{trackId}`.
- افزودن وضعیت‌های انسانی `pending`/`success`/`failed` برای تولید گزارش.
- حذف سقف تعداد کاندید unresolved در resolve تصاویر برای جلوگیری از صفر شدن اشتباه تعداد تصویر.

## 0.6.0 (2026-02-24)

- مقاوم‌سازی `GET /v1/api/Product/WithoutImageExcel` تا در شرایط timeout/کندی MinIO دچار انتظار طولانی نشود.
- تغییر سطح دسترسی `GET /v1/api/Product/WithoutImageExcel` از احراز هویت عمومی به policy با نام `CatalogServiceAccess`.

## 0.5.0 (2026-02-24)

- افزودن `GET /v1/api/Product/ByCode/{code}` برای دریافت محصول با کد کالا.
- افزودن `GET /v1/api/Product/WithoutImageExcel` برای خروجی اکسل (`.xls`) کالاهای بدون تصویر.
- افزودن قرارداد پاسخ و سناریوهای پذیرش برای هر دو اندپوینت.

## 0.4.0 (2026-02-18)

- اصلاح مسیر bucket تصاویر محصول (`nik-plus`) تا API جزئیات محصول گالری کامل را برگرداند.
- حفظ کالاهای ناموجود در انتهای لیست بدون شکستن ترتیب مرتب‌سازی.

## 0.3.0 (2026-02-17)

- جایگزینی baseline عمومی با مشخصات مبتنی بر منطق واقعی سرویس.
- افزودن توضیح صریح برای مسئولیت‌ها، وابستگی‌ها و سناریوهای منفی.

## 0.2.0 (2026-02-17)

- تکمیل baseline اولیه فایل‌های `overview`، `contracts` و `acceptance`.

## 0.1.0

- ایجاد baseline اولیه مشخصات سرویس.

## 0.9.6 (2026-04-07)

- منبع CDC برای «موجود شدن محصول» به‌درستی به تغییرات موجودی انبار اصلاح شد:
  - ایونت `CatalogProductCreatedIntegrationEvent` همچنان از درج‌های `INV.Item` تولید می‌شود.
  - ایونت `CatalogProductBecameAvailableIntegrationEvent` اکنون از گذار مقدار `Quantity` در `INV.ItemStockSummary` (از `<=0` به `>0`) به‌ازای هر انبار (`StockRef`) تولید می‌شود.
- یک هندلر CDC اختصاصی برای `ItemStockSummary` اضافه شد و mapping مربوطه به‌صورت مستقل از provider رجیستر شد.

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
