[English](./contracts.md) | [فارسی](./contracts.fa.md)

# قراردادهای سرویس کاتالوگ

## آدرس پایه API

- `http://<host>:5267/v1/api`

## قراردادهای جدید

### ۱) دریافت محصول با کد کالا

- متد: `GET`
- مسیر: `/v1/api/Product/ByCode/{code}`
- ورودی:
  - پارامتر مسیر `code` (رشته، اجباری)
- خروجی:
  - `200 OK` با `ProductDto`
  - قرارداد خروجی و mapping دقیقاً معادل `GET /v1/api/Product/{id}` برای همان محصول resolved است.
  - `404 Not Found` اگر محصولی پیدا نشود
  - `400` در خطای اعتبارسنجی

### ۲) خروجی اکسل کالاهای بدون تصویر

- متد: `GET`
- مسیر: `/v1/api/Product/WithoutImageExcel`
- ورودی:
  - کوئری اختیاری: `trackId` (رشته)
- خروجی:
  - `200 OK` با payload وضعیت:
    - `trackId`
    - `status`: `pending` | `success` | `failed`
    - `message`
    - `downloadUrl` (فقط وقتی `status=success`)
    - `requestedAtUtc` و `completedAtUtc`
  - رفتار:
    - بدون `trackId`: اگر job فعال باشد همان وضعیت `pending` برمی‌گردد؛ در غیر این صورت job جدید در پس‌زمینه شروع شده و `pending` برمی‌گردد.
    - با `trackId`: وضعیت جاری همان درخواست برمی‌گردد.
    - برای `trackId` نامعتبر/منقضی وضعیت `failed` با پیام انسانی برگردانده می‌شود.

### ۳) دانلود فایل اکسل کالاهای بدون تصویر

- متد: `GET`
- مسیر: `/v1/api/Product/WithoutImageExcel/Download/{trackId}`
- ورودی:
  - پارامتر مسیر `trackId` (رشته، اجباری)
- خروجی:
  - `200 OK` با فایل اکسل (`application/vnd.ms-excel`، نوع `.xls`) زمانی که گزارش آماده است.
  - `409` وقتی گزارش هنوز در حال تولید است.
  - `422` وقتی تولید گزارش ناموفق بوده است.
  - `404` وقتی `trackId` پیدا نشود یا منقضی شده باشد.
  - ستون‌ها:
    - نام کالا
    - کد کالا
    - موجودی کالا
    - تعداد تصاویر کالا

### ۴) رسانهٔ محصول در خواندن صفحه‌بندی‌شده

- `GET /v1/api/Product` باید برای محصول دارای کد کالا، اگر ورودی cache رسانه وجود ندارد، تصاویر پشتیبانی‌شدهٔ MinIO را resolve کند.
- مجموعهٔ `Media` در پاسخ صفحه‌بندی‌شده باید همان قرارداد رسانهٔ محصول در خواندن با شناسه و کد کالا را داشته باشد.
- نتیجهٔ موفق برای خواندن‌های بعدی لیست/جزئیات cache می‌شود؛ محصول بدون تصویر همچنان پاسخ معتبر با مجموعهٔ خالی `Media` است.

### ۵) فیلتر نوع پرداخت (نوع فروش) در خواندن صفحه‌بندی‌شده

- `GET /v1/api/Product` پارامتر کوئری اختیاری و قابل‌تکرار `saleTypeIds` (مقادیر `Guid`، مثلاً `?saleTypeIds=<id1>&saleTypeIds=<id2>`) را می‌پذیرد.
- وقتی یک یا چند `saleTypeIds` ارسال شود، محصولی نمایش داده می‌شود که حداقل یکی از ردیف‌های مجموعهٔ `Prices[]` آن `SaleTypeId`اش با یکی از شناسه‌های درخواستی مطابقت داشته باشد. عدم ارسال پارامتر (یا ارسال لیست خالی) یعنی بدون فیلتر نوع فروش، دقیقاً مثل رفتار قبلی.
- این فیلتر در هر دو پیاده‌سازی `IProductRepository` یکسان است: `CachedProductRepository` (مسیر SepidarRest/پروداکشن، بر پایهٔ `CatalogDataCache`) و `DirectProductRepository` (مسیر SepidarDB).
- `GET /v1/api/SaleType` اکنون `[AllowAnonymous]` است و منبع فروشگاه برای نوع‌های فروش واقعی و فعلاً ثبت‌شده (شناسه + عنوان، مثل نقدی / یک‌ماهه) برای ساخت گزینه‌های همین فیلتر است. مصرف‌کننده باید خودش پاسخ را به `isAvailable == true` فیلتر کند؛ خود endpoint این فیلتر را سمت سرور انجام نمی‌دهد.

## قواعد موجود

- API عمومی نباید شناسه داخلی یا پروایدر را در قراردادها نشت دهد.
- کوئری‌های محصول همه کالاها را بدون فیلتر ضمنی `IsActive`، `IsSellable` یا `ItemType` برمی‌گردانند.
- کالاهای بدون قیمت با `Prices` خالی و `MinPrice`/`MaxPrice` برابر `null` برگردانده می‌شوند.
- در حالت پروایدر `SepidarDB`، موجودی محصول در `ProductDto` باید از `INV.ItemStockSummary` محاسبه شود:
  - اگر `stockId` توسط فراخوان ارسال شود، فقط موجودی همان انبار برگردد.
  - اگر `stockId` ارسال نشود، جمع موجودی همه انبارهای همان کالا برگردد.
- در حالت پروایدر `SepidarDB`، قیمت فروش محصول در `ProductDto` باید فقط از رکوردهای `SLS.PriceNoteItem` استخراج شود:
  - آخرین `PriceNoteItem` به‌ازای هر کالا+نوع فروش، قیمت جاری است؛ یک رکورد قیمت به سال مالی‌ای که در آن ثبت شده محدود نیست، یعنی رکورد یک سال مالی قبل هم تا وقتی رکورد جدیدتری جایگزینش نشده، معتبر است،
  - وقتی `applyCurrentFiscalYear` فعال باشد، فقط رکوردی که تاریخش بعد از پایان سال مالی جاری باشد (هنوز اجرا نشده) کنار گذاشته می‌شود؛ هیچ محدودیت پایینی (سال مالی حداقلی) وجود ندارد،
  - جدول `INV.InventoryReceiptItem` (قیمت رسید خرید از تامین‌کننده) هرگز نباید به‌عنوان کاندید قیمت فروش استفاده شود — این جدول قیمتی که فروشگاه به تامین‌کننده پرداخت کرده را ثبت می‌کند، نه قیمت فروش به مشتری. (اصلاح‌شده در ۲۰۲۶-۰۹-۰۹: این جدول قبلاً هر وقت هیچ `PriceNoteItem`ای با محدودهٔ سخت‌گیرانهٔ سال مالی جاری مطابقت نداشت، به‌عنوان «کاندید قیمت فروش» اضافه می‌شد که باعث می‌شد کالا با قیمت خریدش به فروش برسه.)
  - فیلدهای `ConsumerFee` و `Prices` در API محصول باید طبق قوانین بالا، وقتی رکورد `PriceNoteItem` معتبری وجود دارد یک قیمت فروش معتبر برگردانند، و در غیر این صورت درست هیچ قیمتی برنگردانند، نه یک قیمت جایگزین.

- نمایش محصول فقط برای کالاهای فعال و قابل‌فروش انجام می‌شود.
- دادهٔ کش‌شدهٔ کاتالوگ فقط بهینه‌سازی read-model/نمایش فروشگاه است و مرجع نهایی ثبت موجودی یا قیمت checkout نیست. مسیر authoritative متعلق به Catalog، `POST /v1/api/Catalog/CheckoutValidate` است: درست پیش از checkout کش را دور می‌زند و از SepidarGateway می‌خواند. درخواست شامل کالا، تعداد درخواستی، نوع فروش و واحد است و پاسخ، موجودی نهایی، قیمت، مالیات، ارز و انبار را برمی‌گرداند. اگر خواندن پروایدر ناموفق باشد، پاسخ non-authoritative برمی‌گردد تا Basket قبل از ایجاد سفارش/پرداخت fail-closed شود.

## قرارداد ایونت یکپارچه‌سازی Change Tracking

- وقتی `CT:Enabled=true` باشد، SQL Server Change Tracking تغییرات `INV.Item` و `INV.ItemStockSummary` را برای رویداد داخلی محصول رصد می‌کند.
- خط لوله CT فقط در حالت پروایدر `SepidarDB` ثبت و اجرا می‌شود. در حالت `SepidarRest` حتی با وجود کلیدهای تنظیمات CT، hosted service و provider مربوط به SQL Server اصلاً ثبت نمی‌شوند.
- `CT:AutoEnable=true`، Change Tracking دیتابیس و جدول‌ها را فعال می‌کند. مقادیر الزامی `CT:RetentionMinutes=1` و `CT:AutoCleanup=true` هستند؛ هیچ CDC، capture table، capture job یا CDC reader استفاده نمی‌شود.
- CT روی SQL Server Express بدون SQL Server Agent کار می‌کند.
- Insert فعلی `INV.Item` ایونت `CatalogProductCreatedIntegrationEvent` و Update فعلی آن `CatalogProductUpdatedIntegrationEvent` و `CatalogProductChangedIntegrationEvent` را منتشر می‌کند.
- Insert یا Update فعلی `INV.ItemStockSummary` با مقدار مثبت، `CatalogProductBecameAvailableIntegrationEvent` را منتشر می‌کند. CT تصویر قبل را نگه نمی‌دارد؛ بنابراین این سیگنال موجودی فعلی است نه تشخیص گذار صفر به مثبت.
- هندلرهای CT در CatalogService ایونت‌ها را روی EventBus (RabbitMQ) منتشر می‌کنند و وابستگی مستقیمی به سرویس خارجی ندارند.
- انواع ایونت:
  - `CatalogProductCreatedIntegrationEvent`
  - `CatalogProductBecameAvailableIntegrationEvent`
- قرارداد تصویر در payload ایونت:
  - هر دو ایونت فیلد اختیاری `ImageUrl` دارند (اولین URL تصویر محصول resolve شده از MinIO).
  - اگر تصویر وجود نداشته باشد یا resolve رسانه ناموفق شود، مقدار `ImageUrl` می‌تواند `null` باشد.
- اسمبلی قرارداد ایونت (DLL):
  - `CatalogService.Contracts` در مسیر `CatalogService/CatalogService.Contracts`
- قرارداد احراز هویت ایونت:
  - ناشر توکن احراز هویت ایونت را از طریق `IEventAuthTokenProvider` در EventBus ضمیمه می‌کند.
  - پیاده‌سازی پیش‌فرض مستقل از پروایدر است و در استقرار فعلی از توکن OIDC client-credentials استفاده می‌شود.

## آخرین به‌روزرسانی

- 2026-05-13

- 2026-09-01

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
