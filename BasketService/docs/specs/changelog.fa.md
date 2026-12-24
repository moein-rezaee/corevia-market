# تغییرات مشخصات BasketService

## 0.5.25 (2026-10-03)
- سبدهای `Locked` پس از انقضای lease پنج‌دقیقه‌ای checkout به‌صورت اتمیک به `Active` برمی‌گردند؛ عملیات نوشتن نیز دیگر قفل تازه را تغییر نمی‌دهند یا دور نمی‌زنند.
- rollback checkout با توکن مستقل و timeout پنج‌ثانیه‌ای انجام می‌شود تا لغو درخواست مرورگر سبد را در وضعیت `Locked` باقی نگذارد.
- نسخهٔ runtime سرویس Basket به `1.1.68` افزایش یافت.

## 0.5.24 (2026-07-30)
- حذف اصلاحی checkout برای entityهایی که relationship fixup در EF از قبل `Deleted` کرده بود اصلاح شد؛ کالای حذف‌شده دیگر به‌صورت ردیف با تعداد صفر و شناسهٔ کالای خالی برنمی‌گردد.
- نسخهٔ runtime سرویس Basket به `1.1.65` افزایش یافت.

## 0.5.23 (2026-07-30)
- حذف BasketItemهای trackشده اصلاح شد تا correctionهای checkout و پاک‌سازی سبد، رکوردهای `ItemId` خالی و تعداد صفر باقی نگذارند.
- پیام کالای زیر آستانه اکنون ناموجود بودن برای فروش را اعلام می‌کند و دیگر پیام متناقض «درخواست ۱، موجودی ۳» نشان نمی‌دهد.
- نسخه runtime سرویس Basket به `1.1.64` افزایش یافت.

## 0.5.22 (2026-07-30)
- اعتبارسنجی checkout در Catalog حالا timeout سی‌ثانیه‌ای، سه retry و فاصلهٔ ۵۰۰ میلی‌ثانیه‌ای دارد تا latency موقت سپیدار/کاتالوگ باعث خطای تصادفی نشود.
- اگر شروع پرداخت قبل از ایجاد تراکنش درگاه شکست بخورد، سبد به Active برمی‌گردد؛ تلاش بعدی quotation را با شناسهٔ سبد در OrderService دوباره استفاده می‌کند و سبد در وضعیت Locked گیر نمی‌کند.
- metadata نسخهٔ runtime سرویس Basket به `1.1.63` افزایش یافت.

## 0.5.21 (2026-07-22)

- پیام اصلاح موجودی در checkout اکنون فارسی و قابل‌فهم است و نام کالا و تعداد درخواستی/موجود را نمایش می‌دهد.
- metadata نسخه runtime سرویس Basket به `1.1.62` افزایش یافت.

[English](./changelog.md) | [فارسی](./changelog.fa.md)

## 0.5.20 (2026-07-21)
- checkout حالا نوع فروش/واحد را به endpoint authoritative موجود در Catalog می‌فرستد و نتیجهٔ زندهٔ قیمت، مالیات، ارز، تعداد و انبار را مستقیماً استفاده می‌کند؛ دیگر قیمت checkout با نتیجهٔ resolve قیمت کش‌شده جایگزین نمی‌شود.
- قرارداد UI نیک‌پلاس برای اصلاح سبد همان `CheckoutValidationFailed` با `errors.adjustments[]` است؛ تا زمانی که کاربر سبد اصلاح‌شده را بررسی و دوباره تلاش نکند، هیچ سفارش یا پرداختی ساخته نمی‌شود.
- metadata نسخه runtime سرویس Basket به `1.1.61` افزایش یافت.

## 0.5.19 (2026-07-21)
- اعتبارسنجی موجودی در checkout به حالت fail-closed تغییر کرد: وقتی `CatalogService` پاسخ authoritative برای اعتبارسنجی نمی‌دهد، پیش از ساخت هر سفارش یا شروع پرداخت، `503 CatalogValidationUnavailable` برمی‌گردد.
- در این اختلال موقت، سبد بدون تغییر حفظ می‌شود و کاربر پس از در دسترس شدن کاتالوگ می‌تواند دوباره تلاش کند.
- metadata نسخه runtime سرویس Basket به `1.1.60` افزایش یافت.

## 0.5.18 (2026-07-06)
- key کش قیمت resolveشده version شد تا بعد از تغییر سیاست قیمت Catalog به بالاترین fee سپیدار، قیمت‌های checkout قدیمی از کش Basket استفاده نشوند.
- metadata نسخه runtime سرویس Basket به `1.1.59` افزایش یافت.

## 0.5.17 (2026-07-04)
- checkout حالا totalهای سبد را از snapshot نهایی آیتم‌های validateشده، قبل از lock و checked out شدن سبد، persist می‌کند تا سبدهای checkoutشده total صفر/قدیمی نداشته باشند در حالی که مبلغ سفارش و پرداخت درست است.
- metadata نسخه runtime سرویس Basket به `1.1.58` افزایش یافت.

## 0.5.16 (2026-04-28)
- checkout دیگر وقتی فقط فراخوانی `checkout-validate` موقتاً unavailable باشد، با `CatalogValidationUnavailable` به‌صورت blocking fail نمی‌شود؛ در این حالت با snapshot فعلی سبد ادامه می‌دهد و اجازه می‌دهد مسیر ایجاد سفارش از stock fallback استفاده کند.
- snapshotهای partial یا متناقض validate همچنان non-authoritative هستند و نباید باعث کاهش/حذف مبتنی بر موجودی در سبد شوند.
- نسخه runtime سرویس Basket به `1.1.53` bump شد.

## 0.5.15 (2026-04-28)
- اگر validate/price مربوط به Catalog فقط بخشی از اقلام checkout را برگرداند یا برای یک کالا ردیف‌های متناقض داشته باشد، پاسخ به‌عنوان اختلال موقت Catalog تفسیر می‌شود و حذف/کاهش server-side انجام نمی‌شود.
- در خطاهای قطعی `4xx` مربوط به sync سبد، فرانت دیگر با auto-refresh مخرب، snapshot محلی تازه را wipe نمی‌کند و تغییرات اخیر کاربر حفظ می‌شوند.
- نسخه runtime سرویس Basket به `1.1.52` bump شد.

## 0.5.14 (2026-04-26)
- اختلال موقت Catalog در validate/price از عدم انطباق قطعی موجودی جدا شد.
- checkout دیگر در خطاهای timeout/invalid-response/unreachable مربوط به Catalog، آیتم‌های سبد را خودکار حذف یا کاهش نمی‌دهد.
- کدهای قطعی `CatalogValidationUnavailable` و `CatalogPricingUnavailable` برای خطاهای gateway-facing checkout اضافه شد.
- نسخه runtime سرویس Basket به `1.1.51` bump شد.

## 0.5.13 (2026-04-22)
- lookupهای مشتری با `fresh=true` از مسیرهای داغ checkout و همگام‌سازی آدرس حذف شدند تا Basket از snapshot کش‌شده‌ی Customer استفاده کند و به‌جای refresh اجباری Sepidar، پاسخ سریع و پایدار بگیرد.
- timeoutهای `customer_service_unavailable` در فلوهای login-then-checkout که latency خواندن مشتری/سپیدار بالا بود، برطرف شد.
- نسخه runtime سرویس Basket به `1.1.50` bump شد.

## 0.5.12 (2026-04-18)
- overrideهای legacy مربوط به limitهای سبد (`BASKET_LIMITS_MAX_ITEMS` و `BASKET_LIMITS_MAX_TOTAL_PRICE`) از startup و `.env` محلی Basket حذف شدند.
- قرارداد canonical runtime شفاف شد: `BasketLimits` یک config غیرحساس است و باید فقط در defaultهای `appsettings.json` و app-config در Consul نگه‌داری شود، نه در `.env` و نه در Vault.

## 0.5.11 (2026-04-18)
- هم‌ترازی migration runtime سرویس BasketService با قراردادهای shared تکمیل شد:
  - resolver محلی discovery حذف و resolve وابستگی‌ها به helper مشترک `ResolveBaseUrlOrThrow` منتقل شد،
  - `BaseUrl`های مستقیم وابستگی‌های داخلی از `appsettings.json` حذف و پیکربندی consumerها به `ServiceDiscovery:Services` منتقل شد،
  - کلیدهای `*_BASE_URL` فقط به‌عنوان fallback سازگار در `.env` باقی ماندند،
  - referenceهای لازم `ServiceDiscoveryExtension` برای پروژه‌های Basket API/Infrastructure اضافه شد،
  - نسخه runtime سرویس به `1.1.49` bump شد.

## 0.5.10 (2026-04-12)
- بوت‌استرپ `Program.cs` به `ConfigLoaderExtension` مهاجرت شد تا مقادیر متمرکز Consul/Vault قبل از bind شدن optionها و رجیستریشن سرویس‌ها merge شوند.
- قرارداد discovery-first در زیرساخت حفظ شد و `BASE_URL`های محیطی فقط نقش fallback هنگام اختلال providerها را دارند.

## 0.5.9 (2026-04-11)
- قرارداد اصلاح تعداد در checkout یکپارچه شد: عبور از `MaxQuantity` هم در همان مسیر `CheckoutValidationFailed` مدیریت می‌شود.
- قبل از برگرداندن خطا، کاهش تعداد به مقدار مجاز به‌صورت server-authoritative در سبد ذخیره می‌شود.
- پاسخ `CheckoutValidationFailed` حالا خطوط اصلاح ساختاریافته را در `errors.adjustments[]` با فرمت `Item {itemId}: requested {qty}, available {qty}` برمی‌گرداند تا auto-correct کلاینت قطعی باشد.

## 0.5.6 (2026-03-29)
- اعتبارسنجی `Checkout` روی سرور self-healing شد: اگر موجودی تغییر کرده باشد، حذف/کاهش اقلام ابتدا در سبد ذخیره می‌شود و بعد خطای `CheckoutValidationFailed` برمی‌گردد.
- خواندن سبد، snapshot ناقص آیتم‌ها (`TitleSnapshot` / `ProductSnapshot`) را از داده‌های کاتالوگ ترمیم می‌کند تا نام کالا بعد از رفرش بلافاصله قابل‌نمایش باشد.
- ردیف‌های خراب سبد با شناسه کالای خالی یا تعداد نامعتبر در چرخه معمول خواندن/نوشتن پاک‌سازی می‌شوند.

## 0.5.7 (2026-03-30)
- مسیرهای پایداری `Checkout` و حذف آیتم سبد harden شدند تا conflictهای قابل‌بازیابی از جنس duplicate-key / EF concurrency به‌صورت قطعی `409 BasketPersistenceConflict` برگردند و به `500` کنترل‌نشده ختم نشوند.
- برای تماس‌های `CustomerService` و `CatalogService` در checkout، سیاست timeout محدود + retry کم‌تعداد اعمال شد تا زنجیره درخواست طولانی و ناپایدار نشود.
- قراردادها و سناریوهای پذیرش checkout برای fail-fast شدن وابستگی‌ها و خطاهای تعارض قطعی به‌روزرسانی شد.

## 0.5.8 (2026-03-30)
- مسیر پایداری حذف آیتم سبد به semantics حذف مستقیم ردیف (`ExecuteDelete` + به‌روزرسانی زمان سبد) بازطراحی شد تا side effect از جنس re-insert در آپدیت aggregate رخ ندهد.
- فلو حذف همچنان idempotent باقی ماند و بعد از persistence، snapshot سبد دوباره از سرور خوانده می‌شود تا پاسخ همگام برگردد.

## 0.5.5 (2026-02-22)
- هندل timeout/cancel انتظار لاک کاربر در `MeController.RunLockedMutationAsync` سخت‌گیرانه شد: به‌جای خطای کنترل‌نشده `500` از جنس `OperationCanceledException`، تعارض قطعی `409` با کد `BasketMutationInProgress` برمی‌گردد.
- خطای کاذب انتخاب روش پرداخت در بازه checkoutهای طولانی کاهش یافت، چون در قفل‌بودن سبد پاسخ سریع و قابل‌فهم تعارض برمی‌گردد (refresh/retry).
- lookup تکراری `CustomerId` داخل checkout حذف شد و از مقدار resolve‌شده قبلی reuse می‌شود تا latency در کندی سرویس مشتری کمتر شود.

## 0.5.4 (2026-02-22)
- ریس بین `GET /v1/api/Me/Basket` و مسیرهای write رفع شد؛ `GetBasket` زیر همان لاک کاربر اجرا می‌شود که برای mutationها استفاده می‌شد.
- مسیر خطای کاذب `DbUpdateConcurrencyException` برای آیتم جدید سبد رفع شد؛ repository در به‌روزرسانی aggregate، برای ردیف‌های غیرموجود وضعیت `Added` را به‌صورت صریح اعمال می‌کند.
- بعد از افزودن/ویرایش آیتم همراه با رفرش همزمان، فلو checkout پایدار شد و در حالت persistence موفق دیگر خطای کاذب `EmptyBasket` برنمی‌گردد.

## 0.5.3 (2026-02-22)
- ریسِ پاسخ موفق کاذب در `AddItem` رفع شد: بعد از conflict قابل‌بازیابی، قبل از پاسخ موفق وضعیت پایدار از repository دوباره verify می‌شود.
- مسیر `MergeGuestBasket` سخت‌گیرانه شد تا روی write ناپایدار پاسخ موفق برنگرداند؛ در صورت عدم تایید پایداری ادغام، تعارض قطعی (`BasketMergePersistenceConflict`) برگردانده می‌شود.

## 0.5.2 (2026-02-22)
- رگرسیون merge برای آیتم‌های جدید مهمان بدون `SaleTypeId` رفع شد؛ در این مسیر دوباره قیمت پایه/متادیتا دریافت می‌شود.
- جلوگیری شد از اینکه بعد از merge در مسیر checkout، سبد سرور به اشتباه خالی دیده شود؛ lookup محصول فقط برای آیتم جدیدِ بدون نوع فروش بازگردانده شد.

## 0.5.1 (2026-02-22)
- هندل null برای `POST /v1/api/Me/Basket/Merge` اصلاح شد تا وقتی payload آیتم‌های مهمان خالی/ارسال‌نشده است، خطای کنترل‌نشده `500` رخ ندهد.
- رفتار endpoint ادغام حفظ شد و در نبود `GuestBasketItems`، مقدار پیش‌فرض لیست خالی اعمال می‌شود.

## 0.4.0 (2026-02-19)
- قرارداد صریح تعارض `Checkout` در حالت چنددستگاهی اضافه شد (`CheckoutInProgress`، `BasketAlreadyCheckedOut`، `BasketStateConflict`).
- سیاست مرجع‌بودن سرور برای یکپارچگی سبد و الزام بازخوانی خودکار کلاینت پس از تعارض `409` مستندسازی شد.

## 0.5.0 (2026-02-22)
- مسیر ادغام سبد مهمان برای حالت سبدهای سنگین harden شد تا timeout/cancellation کنترل‌نشده ندهد.
- رفتار ادغام best-effort مستند شد تا به‌جای خطای عمومی `500`، snapshot سبد قابل بازیابی بماند.

## 0.3.0 (2026-02-17)
- متن پایه عمومی با محتوای مبتنی بر منطق واقعی سرویس جایگزین شد.
- یادداشت‌های صریح مسئولیت، وابستگی و سناریوهای منفی به مستند اضافه شد.

## 0.2.0 (2026-02-17)
- مجموعه مشخصات پایه سرویس (`overview`، `contracts`، `acceptance`) تکمیل شد.

## 0.1.0
- نسخه ابتدایی مشخصات سطح سرویس ایجاد شد.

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
