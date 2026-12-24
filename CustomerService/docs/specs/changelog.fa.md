# تاریخچه تغییرات Spec مهاجرت Runtime برای CustomerService

## 1.0.26 (2026-10-31)
- **مشتری ساخته‌شده از سفارش فروشگاه اینترنتی حالا مثل مشتری واردشده در سپیدار است.** (۱) فیلدهای «نام (۲)» و عنوان انگلیسی تفصیلی همان متن فیلدهای اصلی‌اند، نه ترجمهٔ حرف‌به‌حرف انگلیسی. (۲) نام، عنوان تفصیلی و شهر با حروف عربی سپیدار (ي و ك) ذخیره می‌شوند تا جستجوی سپیدار آن‌ها را پیدا کند؛ جستجوی نام هم از همین شکل‌ها استفاده می‌کند. (۳) عنوان تفصیلی «نام و بعد نام خانوادگی» است. (۴) کلیدهای اختیاری جدید `ServiceProvider:SepidarDb:CustomerDlCodeMin` و `CustomerDlCodeMax` (در Consul برابر `service-provider/sepidar-db/customer-dl-code-min` و `-max`): کد تفصیلی بعدی مشتری برابر بیشترین کد داخل آن بازه به‌علاوهٔ یک است؛ بدون مقدار همان 50000..89999 می‌ماند. (۵) `CustomerCategoryForTax` برابر ۲ (عادی) است، نه ۱ (Pos). (۶) نوع تلفن ۲ (موبایل) است، نه ۱ (دفتر کار). (۷) `POST /v1/api/RealCustomer` فیلدهای `address`، `city`، `province` و `postalCode` را می‌پذیرد و نشانی اصلی (نوع ۳، «شهر - نشانی»، شهر از `GNR.Location`، رقم‌های کد پستی) را ذخیره می‌کند؛ کد ملی هم ذخیره می‌شود (سرویس سفارش حالا آن را می‌فرستد). مشتری‌های موجود تغییر نمی‌کنند. نسخهٔ انتشار CustomerService به `1.3.29` رسید.

## 1.0.25 (2026-10-26)
- `GET /v1/api/Customer/Paged` دیگر برای هر جستجو همهٔ مشتریان را بارگذاری و join نمی‌کند. عملیات جدید مخزن `GetCandidatesAsync` کوئری SQL را بر اساس کد ملی، تلفن، نام و نام خانوادگی محدود می‌کند (ابرمجموعهٔ فیلترهای substring درون‌حافظه که بعد از آن همچنان اجرا می‌شوند، پس نتیجه یکسان است)؛ بدون این فیلترها همان بارگذاری کامل قبلی استفاده می‌شود. پارامتر جدید `exact=true` باعث می‌شود کد ملی و نام‌ها به‌جای شمول با برابری مقایسه شوند (جستجوی مستقیم)؛ سرویس Order آن را می‌فرستد. سرویس Order این endpoint را برای هر سفارش (جستجوی کد ملی) صدا می‌زند و هر فراخوانی ۳ تا ۴ ثانیه و گاهی بیش از timeout ‏۳۰ ثانیه‌ای فراخواننده طول می‌کشید؛ همین باعث می‌شد job سینک سفارش در بیشتر اجراها شکست بخورد.
- پروژهٔ `CustomerService.Application.Tests` با یک تست handler اضافه شد. نسخهٔ انتشار CustomerService به `1.3.28` رسید.

## 1.0.24 (2026-10-19)
- کلید اختیاریِ مخصوص مشتری `ServiceProvider:SepidarDb:DefaultCustomerGroupingRef` (در Consul برابر `service-provider/sepidar-db/default-customer-grouping-ref` و از جنس `GNR.Grouping.GroupingID`) اضافه شد. وقتی مشتری از طریق پروایدر SepidarDB بدون دستهٔ قابل‌تشخیص ساخته شود، `GNR.Party.CustomerGroupingRef` روی آن مقدار تنظیم می‌شود. در نبود مقدار، رفتار قبلی حفظ می‌شود و مشتری‌های دیگر تغییر نمی‌کنند. مشتری‌های موجود تغییر نمی‌کنند.
- کلید به `appsettings.example.json` اضافه شد.
- نسخه runtime/application سرویس CustomerService به `1.3.27` افزایش یافت. build محلی روی ایستگاه نویسنده ممکن نیست (restore از Nexus خطای 401 می‌دهد)؛ build و تست در pipeline اجرا می‌شود.

## 1.0.23 (2026-09-18)
- علت اصلی واقعی تأخیر چند دقیقه‌ای (تا حدود ۳ دقیقه، گزارش‌شده زنده روی production برای شماره `09153366035`) قبل از نمایش نام/مانده‌حساب مشتری در صفحه پروفایل رفع شد: مسیر `forceRefresh` توی `SepidarCustomerRepository.GetByPhoneAsync` بدون قید و شرط `SepidarDataCache.RefreshCustomersAsync()` رو صدا می‌زد — یه بازخوانی کامل و بدون محدودیت زمانی از *کل* لیست مشتریان سپیدار — حتی قبل از اینکه اصلاً مشتری درخواست‌شده رو پیدا کنه. از اونجایی که `Me/Customer` به‌صورت پیش‌فرض `fresh=true` هست (۱.۰.۲۲)، هر بار لود صفحه پروفایل همین بازخوانی کامل و نامحدود رو trigger می‌کرد، که روی یه tenant با لیست مشتری بزرگ از هر timeout فرانت‌اند/gateway هم بیشتر طول می‌کشید. این رفتار مسیر hydration هدفمند و محدودشده (`TryHydrateWithBudgetAsync`، بودجه ۴ ثانیه‌ای) که توی ۱.۰.۲۲ دقیقاً برای همین دلیل اضافه شده بود رو کاملاً دور می‌زد.
- بازخوانی کامل و حریصانه‌ی لیست از مسیر `forceRefresh` حذف شد. مانده‌حساب تازه برای مشتری درخواست‌شده الان فقط از طریق همون فراخوانی هدفمند و محدودشده‌ی `TryHydrateWithBudgetAsync` به‌دست میاد؛ خود لیست مشتریان همچنان طبق TTL خودش از طریق snapshot cache موجود خودبه‌خود تازه میشه، بدون تأثیر از این تغییر.
- نسخه runtime/application سرویس CustomerService به `1.3.26` افزایش یافت.

## 1.0.22 (2026-09-18)
- مقدار پیش‌فرض `fresh` در `GET /v1/api/Me/Customer` (خواندن پروفایل خود کاربر لاگین‌شده) از `false` به `true` تغییر کرد. فیکس قبلی (۱.۰.۲۱) درست بود در این‌که مسیر عمومی `ByPhone` (مصرف‌شده توسط تسویه سبد خرید و resolver مشتری در InvoiceService) دیگه به‌صورت پیش‌فرض hydration نکنه، ولی فرانت‌اند واقعی پروداکشن endpoint `Me/Customer` رو بدون پارامتر صریح `fresh` صدا می‌زنه، پس مانده‌حساب کاملاً از دست می‌رفت. `Me/Customer` یک endpoint جدا از قرارداد cache-backed مربوط به `ByPhone` هست و روی مسیر همزمان حساس (Basket checkout) قرار نداره، پس می‌تونه هزینه hydration رو تحمل کنه.
- فراخوانی زنده hydration تک‌مشتری سپیدار (در `SepidarCustomerRepository`، هم در `GetByPhoneAsync` با `forceRefresh=true` و هم `GetByIdAsync`) به یک بودجه ثابت ۴ ثانیه‌ای محدود شد (با `CancellationTokenSource` زنجیره‌ای). قبلاً این فراخوانی هیچ timeout مستقلی نداشت و مستقیماً روی پروداکشن بیش از ۸ ثانیه طول کشید — این یک محرک محتمل برای timeout سمت فرانت‌اند هست که ممکنه اشتباهاً به‌عنوان خروج از حساب کاربری تفسیر بشه. حالا در صورت timeout، داده کش‌شده برگردونده میشه به‌جای بلاک بیشتر.
- نسخه runtime/application سرویس CustomerService به `1.3.25` افزایش یافت.

## 1.0.21 (2026-09-18)
- رفع باگ `SepidarCustomerRepository.GetByPhoneAsync`: این متد در هر فراخوانی که رکورد کش‌شده مانده حساب (`AccountingRemainder`) نداشت، بدون توجه به مقدار `forceRefresh`/`fresh`، به‌صورت همزمان (synchronous) داده کامل مشتری را از سپیدار می‌خواند — این کار ناقض قرارداد مستندشده بود که می‌گفت مسیر پیش‌فرض `fresh=false` باید فقط بر پایه کش باشد و مصرف‌کنندگان همزمان (تسویه سبد خرید، تشخیص مشتری در InvoiceService) را بلاک نکند. این رفتار حجم درخواست به endpoint تک‌مشتری سپیدار را به‌شدت افزایش می‌داد و باعث timeout می‌شد که به نوبه خود باعث خالی نمایش‌داده‌شدن لیست فاکتورها (تایم‌اوت resolver مشتری در InvoiceService و برخورد با آن به‌عنوان «یافت‌نشد») و خالی نمایش‌داده‌شدن مانده حساب (خطای خاموش‌شده hydration و بازگشت داده کش‌شدهٔ قدیمی) می‌شد.
- حالا hydration زنده فقط وقتی `forceRefresh` (`fresh=true`) باشد اجرا می‌شود؛ مسیر پیش‌فرض همیشه داده کش‌شده را بدون بلاک‌شدن برمی‌گرداند.
- نسخه runtime/application سرویس CustomerService به `1.3.24` افزایش یافت.

## 1.0.20 (2026-07-30)
- timeout عمومی سپیدار به ۳۰ ثانیه بازگردانده شد تا snapshot سرد مشتری ساخته شود و همهٔ خواندن‌های فهرست کامل پس از دو ثانیه شکست نخورند.
- نسخهٔ CustomerService به `1.3.21` افزایش یافت.

## 1.0.19 (2026-07-30)
- تنظیم Consul-backed مربوط به `Sepidar:TimeoutSeconds` روی HttpClient احراز هویت‌شده سپیدار اعمال شد تا خواندن `fresh=true` پیش از timeout کلاینت به نسخه cacheشده برگردد.
- نسخه runtime/application سرویس CustomerService به `1.3.20` افزایش یافت.

## 1.0.18 (2026-07-30)
- قرارداد ثبت‌نام، ایجاد و ویرایش مشتری حقیقی حالا برای نام و نام خانوادگی فقط حروف و فاصلهٔ فارسی را می‌پذیرد.
- نسخه runtime/application سرویس CustomerService به `1.3.19` افزایش یافت.

[English](./changelog.md) | [فارسی](./changelog.fa.md)

## 1.0.8 (2026-06-19)

- فیلد `phoneNumber` به قرارداد ایجاد مشتری حقیقی اضافه شد تا اطلاعات هویتی ارسالی OrderService ذخیره شود و lookup بعدی با تلفن همان مشتری سپیدار را پیدا کند.
- ایجاد مشتری حقیقی بر اساس تطبیق دقیق کد ملی، تلفن، ایمیل یا نام و نام خانوادگی idempotent شد؛ در صورت وجود مشتری، همان رکورد برگردانده می‌شود و درج تکراری در `ACC.DL` انجام نمی‌شود.
- تولید شناسه سپیدار منحصراً از مسیر `FMK.spGetNextId` حفظ شد.
- نسخه runtime سرویس از `1.3.5` به `1.3.6` افزایش یافت.

## 1.0.7 (2026-05-29)

- ایجاد مشتری در حالت Sepidar DB طوری اصلاح شد که به ستون‌های quantity credit که در برخی اسکیمای قدیمی وجود ندارند ارجاع ندهد و درج موفق شود.
- نسخه runtime سرویس از `1.3.3` به `1.3.4` افزایش یافت (`CustomerService.Api.csproj` و `CustomerService.Api/.env`).

## 1.0.6 (2026-05-29)

- دسترسی `POST /v1/api/RealCustomer` برای توکن سرویس با scope `customer.write` (policy `CustomerWriteAccess`) فعال شد تا جریان ثبت سفارش‌های پایین‌دستی پشتیبانی شود.
- نسخه runtime سرویس از `1.3.2` به `1.3.3` افزایش یافت (`CustomerService.Api.csproj` و `CustomerService.Api/.env`).

## 1.0.5 (2026-05-09)

- هندلرهای ناقص Command دسته‌بندی در `CustomerService.Application` تکمیل شد (`CreateCategory`، `UpdateCategory`، `DeleteCategory`) و به `ICustomerCategoryRepository` متصل شد.
- توضیحات قرارداد در README سرویس برای رفتار وابسته به پروایدر در عملیات نوشتن دسته‌بندی به‌روزرسانی شد (در `Database` پشتیبانی می‌شود و در `Rest` پاسخ عدم پشتیبانی در سطح پروایدر برمی‌گردد).
- نسخه runtime سرویس از `1.3.1` به `1.3.2` افزایش یافت (`CustomerService.Api.csproj` و `CustomerService.Api/.env`).

## 1.0.4 (2026-04-14)

- شواهد runtime از طریق SSH روی سرور production و با دسترسی localhost/runtime-network جمع‌آوری شد:
  - `GET http://localhost:5265/health` با کد `200` پاسخ داد.
  - `GET http://localhost:5265/` با کد `200` پاسخ داد و نسخه runtime را `1.3.0` گزارش کرد.
  - خواندن Consul KV برای `nikplus/online-shop/prd/customer-service` با کد `200` موفق بود (تعداد 42 کلید مشاهده شد).
  - خواندن Vault KV v2 برای `kv/data/nikplus/online-shop/prd/customer-service` با کد `200` موفق بود.
  - query مربوط به Consul discovery یعنی `v1/health/service/customer-service?passing=true` با کد `200` و یک registration سالم برگشت.
  - شناسه‌های canonical تایید شدند:
    - `ServiceID=nikplus-prd-online-shop-customer-service-5265`
    - `CheckID=service:nikplus-prd-online-shop-customer-service-5265`
- gap عملیاتی باقی‌مانده ثبت شد:
  - مقدار فعلی `Check.Name` در Consul برابر `Service 'customer-service' check` است و طبق قرارداد باید به `customer-service-health` نرمال شود.

## 1.0.3 (2026-04-14)

- چک‌لیست اختصاصی runtime migration برای سرویس اضافه شد:
  - `CustomerService/docs/RUNTIME_MIGRATION_CHECKLIST.md`
  - `CustomerService/docs/RUNTIME_MIGRATION_CHECKLIST.fa.md`
- بخش وضعیت فعلی در overview با ترتیب bootstrap پیاده‌سازی‌شده و شکل فعلی `.env` هم‌تراز شد.
- مراحل شواهد عملیاتی تا زمان دسترسی واقعی به Consul/Vault/discovery به‌صورت blocked ثبت شد.

## 1.0.2 (2026-04-14)

- خوانایی واقعی providerها روی سرور برای `nikplus/online-shop/prd/customer-service` تایید شد:
  - خواندن Consul KV با token runtime موفق بود.
  - خواندن Vault با وضعیت `200` انجام شد.
- رجیستری canonical سرویس CustomerService در Consul ثبت و وضعیت health آن `passing` تایید شد:
  - `ServiceID=nikplus-prd-online-shop-customer-service-5265`
  - `CheckID=service:nikplus-prd-online-shop-customer-service-5265`

## 1.0.0 (2026-04-10)

- مجموعه spec سرویس به ساختار runtime-migration (overview/contracts/acceptance) منتقل شد.
- قراردادهای صریح Consul/Vault/bootstrap/discovery مطابق `docs/RUNTIME_MIGRATION_CHECKLIST.md` اضافه شد.
- جزئیات قرارداد CI برای کلیدهای مشترک provider و مشتق suffix مخصوص سرویس افزوده شد.
- گیت‌های observability برای fallback و validation نهایی rollout اضافه شد.

## 1.0.1 (2026-04-11)

- فرمت scope برای قراردادهای احراز هویت سرویس به‌صورت نقطه‌ای (`customer.read`/`customer.write`/`customer.self`) یکدست شد.

## 0.3.0 (2026-02-17)

- baseline عمومی با محتوای آگاه از منطق سرویس جایگزین شد.
- یادداشت‌های صریح مسئولیت/وابستگی/سناریوهای منفی به قرارداد افزوده شد.

## 0.2.0 (2026-02-17)

- baseline اولیه specهای سرویس (`overview`، `contracts`، `acceptance`) تکمیل شد.

## 0.1.0

- baseline اولیه spec سرویس ایجاد شد.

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
