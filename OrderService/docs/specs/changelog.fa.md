# OrderService Spec Changelog (فارسی)

## 1.2.48 (2026-11-05)
- پیش‌فاکتوری که در SepidarDB ساخته می‌شود حالا نشانی مشتری را دارد: `SLS.Quotation.PartyAddressRef` نشانی اصلی مشتری است (`GNR.PartyAddress`، اول اصلی، بعد کمترین شناسه). قبلاً خالی بود و کادر «آدرس» پیش‌فاکتور خالی می‌ماند. مشتری بدون نشانی همچنان خالی می‌ماند. نسخهٔ انتشار OrderService به `1.2.48` رسید.

## 1.2.47 (2026-11-04)
- تنظیم جدید مشتری `ServiceProvider:SepidarDb:QuotationNoteInExtraData` (در Consul برابر `service-provider/sepidar-db/quotation-note-in-extra-data`، پیش‌فرض `false` یعنی بدون تغییر). برای مشتری SepidarDB توضیحات پیش‌فاکتور را به‌صورت «توضیحات» تب «اطلاعات تکمیلی» پیش‌فاکتور می‌نویسد؛ سپیدار آن را به‌صورت `Note` یک ردیف `FMK.ExtraData` (نوع موجودیت `SG.Sales.InvoiceManagement.Common.DsQuotation`، `EntityRef` برابر شناسهٔ پیش‌فاکتور، شناسه از مولد شناسهٔ سپیدار) نگه می‌دارد و این ردیف در همان تراکنش پیش‌فاکتور نوشته می‌شود؛ در این حالت چیزی روی سطرهای پیش‌فاکتور نوشته نمی‌شود. قبلاً توضیحات در ستون شرح سطر اول می‌رفت و صفحهٔ خود سپیدار آن را به‌عنوان توضیحات پیش‌فاکتور نشان نمی‌دهد. نسخهٔ انتشار OrderService به `1.2.47` رسید.

## 1.2.46 (2026-11-03)
- SepidarDB: هر سطر پیش‌فاکتور برای انبارش ثبت می‌شود. `stockId` خود سطر (و در نبودش `stockId` سفارش) در `SLS.QuotationItem.StockRef` نوشته می‌شود؛ می‌تواند شناسهٔ ساده انبار سپیدار (مثلاً `1`، انبار حسابداری مشتری که sync می‌فرستد) یا شناسهٔ کسب‌وکار باشد. قبلاً فقط GUID شناسهٔ کسب‌وکار فهمیده می‌شد، پس پیش‌فاکتورِ ساخته‌شده توسط sync انبار روی سطرهایش نداشت. نسخهٔ انتشار OrderService به `1.2.46` رسید.

## 1.2.45 (2026-11-01)
- کلید `QuotationCommissionBroker:RequireWooGatewayMarker` (در Consul برابر `quotation-commission-broker/require-woo-gateway-marker`) در `appsettings.example.json` اعلام شد. installer هر کلید Consul مشتری را با این فایل اعتبارسنجی می‌کند و کلیدِ اضافه‌شده در 1.2.44 در آن نبود؛ پس pipeline مشتری برای هر پروفایلی که آن را می‌گذاشت شکست می‌خورد. بدون تغییر رفتار. نسخهٔ انتشار OrderService به `1.2.45` رسید.

## 1.2.44 (2026-10-31)
- وقتی سفارش در CustomerService مشتری می‌سازد، کد ملی سفارش هم فرستاده می‌شود (قبلاً حذف می‌شد و طرف حساب سپیدار کد ملی نداشت). نشانی، شهر، استان و کد پستی از قبل فرستاده می‌شدند. کلید اختیاری جدید `QuotationCommissionBroker:RequireWooGatewayMarker` (در Consul برابر `quotation-commission-broker/require-woo-gateway-marker`، پیش‌فرض `true` یعنی بدون تغییر): با مقدار `false` ردیف واسط تنظیم‌شده روی هر پیش‌فاکتوری که از این سرویس ساخته می‌شود نوشته می‌شود، مستقل از نشانهٔ توضیحات، جریان رسید و درگاه پرداخت. نسخهٔ انتشار OrderService به `1.2.44` رسید.

## 1.2.43 (2026-10-27)

- حلقهٔ بی‌پایان انتشار مجدد در outbox پیش‌فاکتور ووکامرس رفع شد. ناشر هر ردیف را بلافاصله پس از انتشار پاک می‌کرد و گذر reconciliation (فقط‌خواندنی) هر پیش‌فاکتور ووکامرس در `ReconciliationLookbackHours` (۲۴ ساعت) اخیر را که ردیف outbox نداشت دوباره درج می‌کرد؛ پس در هر گذر (۲ دقیقه) پیش‌فاکتورهای قبلاً منتشرشده «جاافتاده» حساب می‌شدند و `WooQuotationCreated` برای همه دوباره منتشر می‌شد (در ایتی‌پاژ ۴۳ پیش‌فاکتور و بیش از ۵٬۷۰۰ رویداد تکراری در چهار ساعت و نیم). جدول outbox حالا ستون nullable به نام `PublishedAt` دارد (روی جدول موجود خودکار اضافه می‌شود)؛ ناشر فقط ردیف‌های با `PublishedAt` تهی را می‌خواند و پس از موفقیت آن را ثبت می‌کند؛ reconciliation ردیف‌های منتشرشده را وقتی از بازهٔ lookback به‌علاوهٔ ۲ ساعت قدیمی‌تر شدند پاک می‌کند؛ پس چیزی دوباره منتشر نمی‌شود و جدول محدود می‌ماند. هر رویداد پیش‌فاکتور حالا یک بار منتشر می‌شود (و فقط در شکست دوباره تلاش می‌شود). نسخهٔ انتشار OrderService به `1.2.43` رسید.

## 1.2.42 (2026-10-26)

- جستجوی مشتری با کد ملی، کد مشتری، ایمیل و نام/نام خانوادگی اکنون `exact=true` را به `GET /v1/api/Customer/Paged` می‌فرستد؛ پس CustomerService با یک جستجوی مستقیم برابری در SQL پاسخ می‌دهد نه بارگذاری و فیلتر همهٔ مشتریان. تطابق دقیق از قبل روی پاسخ راستی‌آزمایی می‌شد؛ فقط روش گرفتن نامزدها عوض شده است. اینکه کدام فیلدها و با چه ترتیبی استفاده شوند همچنان سیاست جستجوی خود مشتری است (مثلاً فقط کد ملی برای ایتی‌پاژ). نسخهٔ انتشار OrderService به `1.2.42` رسید.

## 1.2.41 (2026-10-20)

- ارائه‌دهنده‌های احراز هویت رویداد در `OrderService.Api` ثبت شد (`AddServiceEventAuth()` پیش از `AddEventBusExtension`، همان ثبتی که InvoiceService و CatalogService دارند). بدون آن‌ها، فعال‌کردن `EventBus:AuthEnabled` همراه با `ServiceAuth:EventAuthEnabled` باعث می‌شد هر انتشار با پیام `EventBus authentication token was empty` شکست بخورد، چون هیچ `IEventAuthTokenProvider` وجود نداشت و outbox پیش‌فاکتور ووکامرس از انتشار می‌ماند (`EventBus circuit is open`). با تنظیمات پیش‌فرض (احراز هویت خاموش) رفتار تغییر نمی‌کند. با تنظیم `event-auth-enabled` و `service-auth/scope`، رویدادها حالا توکنی را همراه دارند که از طریق کلاینت `order-service` در Identity (scope برابر `event.publish`، نسخهٔ `1.0.51` IdentityService) گرفته می‌شود.
- راستی‌آزمایی در انتظار است: build محلی ممکن نیست (restore از Nexus روی ایستگاه نویسنده 401 می‌دهد)؛ build و تست فقط در pipeline اجرا می‌شود.

## 1.2.40 (2026-10-20)

- تنظیمات احراز هویت رویداد در `appsettings.example.json` اعلام شد تا پروفایل مشتری بتواند آن‌ها را فعال کند: `EventBus:AuthEnabled`، `EventBus:RequireAuthToken`، `ServiceAuth:EventAuthEnabled` و `ServiceAuth:Scope`. مقدارهای پیش‌فرض بدون تغییر (احراز هویت خاموش) است، پس مشتری‌های دیگر رفتار متفاوتی نمی‌بینند. با فعال‌بودن آن‌ها و وجود scope برابر `event.publish` روی کلاینت `order-service` در Identity (نسخهٔ `1.0.51`)، رویدادهای `WooQuotationCreated` و `OrderCreated` مثل CatalogService با توکن احراز هویت‌شده منتشر می‌شوند و InvoiceService لازم نیست رویدادهای بدون توکن را دوباره منتشر کند. کد runtime تغییری نکرد.
- راستی‌آزمایی در انتظار است: build محلی ممکن نیست (restore از Nexus روی ایستگاه نویسنده 401 می‌دهد)؛ build و تست فقط در pipeline اجرا می‌شود.

## 1.2.39 (2026-10-19)

- مهلت پیش‌فاکتور حالا برای هر مشتری قابل تنظیم است: کلید جدید `ServiceProvider:SepidarDb:QuotationExpirationDays` (در Consul برابر `service-provider/sepidar-db/quotation-expiration-days`) مقدار `SLS.Quotation.ExpirationDate` را برابر تاریخ سند به‌علاوهٔ N روز قرار می‌دهد. پیش‌فرض همان ۳۰ می‌ماند و مشتری‌های دیگر تغییر نمی‌کنند؛ ایتی‌پاژ ۵ تنظیم می‌کند. قبلاً ۳۰ روز در `SepidarDbOrderRepository` ثابت بود.
- `QuotationExpirationOptionsTests` و کلید در `appsettings.example.json` اضافه شد.
- راستی‌آزمایی در انتظار است: build محلی ممکن نیست (restore پکیج از Nexus روی ایستگاه نویسنده 401 می‌دهد)، پس build و تست فقط در pipeline اجرا می‌شود.

## 1.2.38 (2026-10-19)

- خطای `Invalid column name 'Description'` در SepidarDB رفع شد: `SLS.Quotation` ستون توضیحات در سطح هدر ندارد (روی دیتابیس تولیدی ایتی‌پاژ تأیید شد؛ فقط `SLS.QuotationItem.Description` با نوع `nvarchar(255)` وجود دارد)، پس نگاشت ستون هدر حذف شد. شرح پیش‌فاکتور، شامل نشانگرهای `GATEWAY` / `PAYMENT_CAPTURED` / `TRANSACTION_ID`، حالا روی سطر اول پیش‌فاکتور (کمترین `RowId`) ذخیره و از همان خوانده می‌شود. هر پیش‌فاکتور دست‌کم یک سطر دارد.
- helper جدید `QuotationHeaderDescription`: متن هدر اول نوشته می‌شود و اگر سطر شرح خودش را دارد بعد از ` | ` می‌آید، با سقف ۲۵۵ نویسه، تا نشانگرها هرگز بریده نشوند.
- INSERT پیش‌فاکتور، خواندن در `QuotationMapper`، `SepidarDbQuotationCommissionBrokerRegistrar` (تصمیم واسط `10007`) و `WooQuotationOutboxReconciliationHostedService` (جست‌وجوی نشانگر) حالا از شرح سطر اول استفاده می‌کنند. رویداد outbox همچنان شرح هدر دریافت‌شده در درخواست را حمل می‌کند.
- `QuotationHeaderDescriptionTests` اضافه شد.
- راستی‌آزمایی در انتظار است: build محلی ممکن نیست (restore پکیج از Nexus روی ایستگاه نویسنده 401 می‌دهد)، پس build و تست فقط در pipeline اجرا می‌شود. پذیرش runtime روی مشتری در انتظار است.

## 1.2.37 (2026-10-19)

- OrderService حالا خودش دیتابیس SQL Server متعلق به کورویا یعنی `CoreviaShared` (با recovery model برابر `SIMPLE`) و اسکیما/جدول `WooOutbox` را می‌سازد، دقیقاً مثل راه‌اندازی دیتابیس IdentityService. یک hosted service جدید به نام `CoreviaSharedDatabaseInitializer` پیش از publisher و reconciliation اجرا می‌شود؛ `QuotationEventOutboxStore.EnsureDatabaseAsync` با لاگین `COREVIA_SHARED_SQLSERVER_*` به `master` وصل می‌شود، فقط در نبود دیتابیس آن را می‌سازد و idempotent و کش‌شده در هر process است. `EnsureTableAsync` اول آن را صدا می‌زند، پس نصب تازهٔ مشتری به آماده‌سازی دستی نیاز ندارد. خطای راه‌اندازی لاگ می‌شود و در نوشتن بعدی Quotation دوباره تلاش می‌شود، نه اینکه سرویس متوقف شود.
- روی دیتابیس تولیدی Sepidar ایتی‌پاژ دیده شد که `SLS.Quotation` ستون `Description` در سطح هدر ندارد (فقط `SLS.QuotationItem` دارد) درحالی‌که پروایدر SepidarDB آن را نگاشت کرده است. بنابراین INSERT پیش‌فاکتور، ثبت کارگزار و reconciliation خروجی با `Invalid column name 'Description'` شکست می‌خورند. در این نسخه رفع نشده؛ محل ذخیرهٔ شرح پیش‌فاکتور منتظر تصمیم است.
- راستی‌آزمایی در انتظار است: SDK لازم .NET روی ایستگاه نویسنده در دسترس نیست، پس build و تست فقط در pipeline اجرا می‌شود. سورس هنوز deploy نشده است.

## 1.2.36 (2026-10-16)

- نگاشت سازگارِ فیلد قدیمی JSON به نام `notes` به شرح Quotation اضافه شد تا نشانگرهای پرداخت/درگاه کلاینت‌های sync قدیمی حفظ شود؛ `description` همچنان فیلد اصلی و مرجع است.

## 1.2.35 (2026-10-12)

- resolve سخت‌گیرانهٔ `ProductCode` صریح upstream پیش از ایجاد مشتری/Quotation اضافه شد. کد پیدا‌نشده یا غیرفعال 400 و اختلال Catalog یا mapping ناقص 502 می‌دهد؛ کد خام ذخیره نمی‌شود و در نبود فیلد، رفتار قدیمی `ItemId` حفظ می‌شود.
- راستی‌آزمایی در انتظار است: تست محلی .NET به‌دلیل نبود SDK لازم `9.0.101` اجرا نشد و فقط `8.0.423` نصب است؛ سورس هنوز merge یا deploy نشده است.

## 1.2.34 (2026-10-03)

- تنظیم مشتری‌محور نوع فروش سربرگ پیش‌فاکتور برای SepidarDB اضافه شد؛ در صورت تنظیم، نوع فروش سربرگ مستقل از نوع فروش قلم‌های ووکامرس است.

## 1.2.33 (2026-10-02)

- تنظیم مشتری‌محور Consul-first برای انتخاب واسط پیش‌فاکتور Woo و درصد سهم اضافه شد؛ ردیف واسط اتمیک با Quotation سپیدار ثبت می‌شود و نگاشت خالی/مبهم باعث rollback خواهد شد.

## 1.2.31 (2026-09-18)

- مقدار واقعی و زنده‌ی commit‌شده‌ی `CONSUL_HTTP_TOKEN`/`VAULT_TOKEN` از فایل `.env` ردیابی‌شده حذف شد. این فایل‌ها فقط نمونه/تمپلیت هستن؛ مقادیر واقعی مثل بقیه سرویس‌ها موقع دیپلوی از متغیرهای CI/CD گیت‌لب inject میشن. طبق تصمیم صریح مالک ریپو، rotate کردن توکن‌های افشاشده لازم نبود.

## 1.2.30 (2026-09-16)

- endpoint مدیریتی CDC و تنظیمات runtime بدون‌استفادهٔ آن حذف شد. OrderService هیچ CDC از SQL Server را فعال یا اجرا نمی‌کند.

[English](./changelog.md) | [فارسی](./changelog.fa.md)

## Purpose

این نسخه فارسی بازبینی و یکپارچه‌سازی شده و به‌عنوان مرجع فارسی نگهداری می‌شود.

## Scope

- ارائه خلاصه فارسی از هدف و کاربرد سند
- ارجاع مستقیم به نسخه انگلیسی برای جزئیات کامل فنی

## Prerequisites

- آشنایی با ساختار مونو‌ریپو
- دسترسی به نسخه انگلیسی سند متناظر

## Configuration

- اصطلاحات و کلیدها مطابق قراردادهای پروژه حفظ می‌شوند.
- نام‌ها و قراردادهای فنی بدون تغییر در ترجمه نگه داشته می‌شوند.

## Run / Usage

- برای تصمیم‌گیری سریع از این نسخه فارسی استفاده کنید.
- برای جزئیات اجرایی کامل به نسخه انگلیسی لینک‌شده مراجعه کنید.

## Validation / Verification

- هم‌راستایی فارسی/انگلیسی باید در هر تغییر حفظ شود.
- صحت لینک زبان مقابل در هر دو فایل بررسی شود.

## Troubleshooting

- اگر محتوای فارسی ناقص بود، نسخه انگلیسی مرجع قطعی است.
- اختلاف محتوایی باید در همان تغییر اصلاح شود.

## Change Log
- 2026-09-15: metadata نسخه runtime سرویس Order به `1.2.29` افزایش یافت تا
  package ویندوز logger فایل محدودشدهٔ مشترک سرویس‌های native کورویا را دربر
  بگیرد.

- 2026-07-31: برای سفارش‌های ورودی چندانباره، مقدار خالی `StockId` حفظ می‌شود و `StockRef` از اقلام quotation سپیدار حذف می‌شود تا سفارش به‌جای رد شدن، در همه انبارها پردازش شود؛ metadata نسخه runtime سرویس به `1.2.28` افزایش یافت.

- 2026-07-01: نسخه `0.5.14` در changelog انگلیسی اضافه شد: تاریخ quotation مستقیم سپیدار بدون جزء زمان ذخیره می‌شود، همه اجزای مبلغ سرآیند و اقلام برای محاسبه `NetPrice` مقدار صریح می‌گیرند و نسخه runtime سرویس به `1.2.17` افزایش یافت.
- 2026-06-28: نسخه `0.5.13` در changelog انگلیسی اضافه شد: verification محصول در Catalog از مقدار قابل تنظیم `CatalogService:TimeoutSeconds` استفاده می‌کند و نسخه runtime سرویس به `1.2.16` افزایش یافت.

- 2026-06-02: ورودی 0.5.12 به changelog انگلیسی اضافه شد: lookup miss قطعی مشتری از خطای provider در CustomerService جدا شد؛ lookup miss می‌تواند customer create کند ولی خطاهای provider بدون customer create باعث failure قابل retry سفارش می‌شوند؛ metadata نسخه runtime سرویس هم به `1.2.14` bump شد.
- 2026-05-31: ورودی 0.5.11 به changelog انگلیسی اضافه شد: کد کالا/SKU دریافتی از sync قبل از persistence در `SepidarDB` از طریق verification محصول در Catalog به BusinessId آیتم سپیدار resolve می‌شود تا آیتم سفارش با کد خام Woo/Catalog باعث خطای FK روی `ItemRef` نشود؛ metadata نسخه runtime سرویس هم به `1.2.13` bump شد.
- 2026-05-31: ورودی 0.5.10 به changelog انگلیسی اضافه شد: نگاشت EF ستون schema-variant سپیدار `SLS.QuotationItem.IsReadyForProductOrder` ignore شد تا ایجاد سفارش روی دیتابیس‌هایی که این ستون را ندارند با 500 fail نشود؛ metadata نسخه runtime سرویس هم به `1.2.12` bump شد.
- 2026-05-29: ورودی 0.5.9 به changelog انگلیسی اضافه شد: ایجاد سفارش در نبود `CustomerId` ابتدا مشتری را از CustomerService resolve یا ایجاد می‌کند و سپس سفارش ثبت می‌شود؛ metadata نسخه runtime سرویس هم به `1.2.11` bump شد.

- 2026-07-21: فاصلهٔ همگام‌سازی کالای سپیدار به ووکامرس از یک دقیقه به پنج دقیقه تغییر کرد تا فشار روی سرور و منبع بالادستی محدود شود؛ metadata نسخهٔ runtime سرویس به `1.2.25` افزایش یافت.
- 2026-07-11: ورودی 0.5.15 به changelog انگلیسی اضافه شد: برای هر Quotation سینک‌شده، reverse index از `ProviderOrderId` به local async order ساخته می‌شود. close/unclose موفق اکنون هم projection محلی مورد استفاده پروفایل و هم cache/snapshot لیست سپیدار را write-through می‌کند؛ reconcile لیست نیز index سفارش‌های قدیمی را self-heal می‌کند. metadata نسخه runtime به `1.2.24` افزایش یافت.
- 2026-07-10: ورودی 0.5.14 به changelog انگلیسی اضافه شد: وضعیت بسته‌شدن local async orderهای checkout قبل از اعمال فیلتر باز/بسته لیست نمایه با Quotation سپیدار reconcile می‌شود. اگر remote list فیلترشده Quotation بسته‌شده را حذف کرده باشد، OrderService همان provider order را مستقیم می‌خواند و cache محلی را به‌روز می‌کند تا پیش‌فاکتور stale باز در نمایه نمایش داده نشود. metadata نسخه runtime سرویس به `1.2.23` افزایش یافت.
- 2026-07-09: ورودی 0.5.13 به changelog انگلیسی اضافه شد: پس از موفقیت بستن یا بازکردن پیش‌فاکتور در سپیدار، وضعیت جدید هم در cache سفارش محلی async و هم در cache/snapshot لیست پیش‌فاکتورها ثبت می‌شود. مسیر واقعی `fresh=true` نیز اضافه شد تا projectionهای local قدیمی با وضعیت بسته‌شدن تازه سپیدار reconcile شوند. metadata نسخه runtime سرویس به `1.2.22` افزایش یافت.
- 2026-07-07: ورودی 0.5.12 به changelog انگلیسی اضافه شد: سفارش‌های async/cache-backed checkout تا وقتی snapshot لیست Quotation سپیدار تازه نشده، در `GET /v1/api/Me/Orders` هم ادغام می‌شوند و وقتی خواندن مشتری از cache غیرخالی نتیجه خالی بدهد یک refresh هدفمند از لیست Quotation انجام می‌شود. همچنین `GET /v1/api/Order/{id}` وقتی BusinessId معتبر Quotation دریافت کند اما لیست cache آن را نداشته باشد، همان Quotation را مستقیم با provider id از سپیدار می‌خواند تا PaymentService بتواند اقلام پیش‌فاکتور پذیرفته‌شده را قبل از ساخت فاکتور مستقل بخواند. metadata نسخه runtime سرویس به `1.2.20` افزایش یافت.
- 2026-07-03: ورودی 0.5.11 به changelog انگلیسی اضافه شد: مسیر `GET /v1/api/Order/{id}` در حالت `SepidarRest` نسبت به local cache آگاه شد تا PaymentService بتواند بعد از verify موفق بانکی، شناسه local order خرید آنلاین را به `providerOrderId` resolve کند؛ provider قدیمی `SepidarDB` هم برای encode/decode شناسه Quotation با entity مجاز `quotation` در BusinessId/ProviderPolicy هم‌راستا شد. metadata نسخه OrderService به `1.2.18` افزایش یافت.
- 2026-07-03: ورودی 0.5.10 به changelog انگلیسی اضافه شد: خواندن self-service لیست پیش‌فاکتورها ابتدا از cache/snapshot سرویس Order استفاده می‌کند و فقط در نبود داده cache به refresh لیست سپیدار fallback می‌کند؛ این کار timeout نمایه کاربری را کاهش می‌دهد و مسیر `/v1/api/Me/Orders` همچنان روی OrderService می‌ماند. metadata نسخه runtime سرویس به `1.2.16` افزایش یافت.
- 2026-06-19: ورودی 0.5.9 به changelog انگلیسی اضافه شد: فایل `OrderService.Api/.env.example` برای کلیدهای bootstrap مرکزی و fallback base URLهای service discovery اضافه شد، قرارداد runtime با Consul-first برای config غیرحساس و Vault-first برای secretها ثبت شد، و metadata نسخه runtime سرویس به `1.2.11` bump شد.
- 2026-04-28: ورودی 0.5.8 به changelog انگلیسی اضافه شد: کلید fallback هویت یکتای cache در self-service سفارش از `DateTime.Ticks` استفاده می‌کند و دیگر به member ناموجود `UtcTicks` وابسته نیست؛ بنابراین build حالت `SepidarRest` دوباره در CI کامپایل می‌شود. metadata نسخه runtime سرویس هم به `1.2.9` bump شد.
- 2026-04-28: ورودی 0.5.7 به changelog انگلیسی اضافه شد: ایجاد سفارش دیگر `StockId` خطی را از Basket به‌صورت سخت‌گیرانه لازم نمی‌داند و در صورت نبود آن، stock پیش‌فرض را از Catalog defaults resolve و روی quotation استفاده می‌کند؛ metadata نسخه runtime سرویس هم به `1.2.8` bump شد.
- 2026-04-28: ورودی 0.5.5 به changelog انگلیسی اضافه شد: قبل از paging در `GET /v1/api/Me/Orders`، quotationهای cache‌شده‌ی تکراری از Sepidar dedupe می‌شوند تا `TotalCount` باد نکند و آیتم‌های صفحه اول در صفحات بعدی تکرار نشوند؛ metadata نسخه runtime سرویس هم به `1.2.6` bump شد.
- 2026-04-23: ورودی 0.5.4 به changelog انگلیسی اضافه شد: resolve مشتری مبتنی بر شماره موبایل برای `Me/Orders` و ایجاد سفارش اصلاح شد تا resolver پاسخ canonical مربوط به `Customer/ByPhone` را به‌صورت DTO مستقیم هم بپذیرد و فقط فرض paged-wrapper نداشته باشد.
- 2026-04-23: ورودی 0.5.3 به changelog انگلیسی اضافه شد: حفظ bootstrap متمرکز با `AddConfigLoaderExtension(...)` به‌عنوان تنها مسیر merge مقادیر Consul/Vault، و غیرفعال شدن initialization مربوط به persistence اختیاری مبتنی بر SQL در حالت non-DB تا startup سرویس در `SepidarRest` به SQL Server وابسته نباشد.
- 2026-04-14: ورودی 0.5.2 به changelog انگلیسی اضافه شد: migration کامل runtime محلی OrderService به `.env` bootstrap-only، تکمیل `ServiceDiscovery:Services` (Sepidar/Identity/Customer/Catalog)، سینک شدن Vault secretهای مصرفی runtime (Redis/RabbitMQ/SQLServer/ServiceAuth)، حذف رجیستر تکراری `AddEventBusExtension`، به‌روزرسانی CI برای inject کردن provider keyهای مشترک، و افزودن چک‌لیست runtime migration اختصاصی سرویس.
- 2026-04-12: ورودی 0.5.1 به changelog انگلیسی اضافه شد: مهاجرت بوت‌استرپ API به `ConfigLoaderExtension` و تثبیت قرارداد discovery-first با fallback محیطی.
- 2026-04-08: حذف محتوای mirror انگلیسی از فایل فارسی و استانداردسازی ساختار فارسی.

## Ownership

- Platform Engineering
