# مشخصات پذیرش BasketService

[English](./acceptance.md) | [فارسی](./acceptance.fa.md)

## سناریوهای مثبت
- سناریوهای اصلی خواندن، Payload و Status مورد انتظار را برمی‌گردانند.
- سناریوهای اصلی نوشتن، داده را درست ذخیره می‌کنند و وضعیت موفقیت صحیح می‌دهند.
- نهایی‌سازی سبد روی یک دستگاه، همان سبد را می‌بندد و جلوی `Checkout` تکراری از وضعیت قدیمی را می‌گیرد.

## سناریوهای منفی
- تعداد بیشتر از موجودی، خطای قطعی `400` برمی‌گرداند.
- پیش‌نیازهای نامعتبر `Checkout`، خطای `400/409` مناسب می‌دهند.
- اگر اعتبارسنجی `Checkout` به‌خاطر تغییر موجودی باعث کاهش/حذف آیتم‌ها شود، وضعیت اصلاح‌شده سبد باید ذخیره شود و در رفرش بعدی دیده شود.
- اگر `Checkout` به‌خاطر عبور تعداد از `MaxQuantity` ناموفق شود، تعدادها باید روی سرور کاهش/ذخیره شوند و پاسخ `400 CheckoutValidationFailed` شامل `errors.adjustments[]` برگردد.
- `Checkout` همزمان از دستگاه دوم، `409` با کد تعارض قطعی برمی‌گرداند.
- سبدی که بیش از پنج دقیقه در `Locked` مانده، در اولین checkout یا نوشتن سبد به‌صورت اتمیک به `Active` برمی‌گردد؛ قفل جدیدتر همچنان به‌عنوان checkout در حال اجرا محافظت می‌شود.
- اگر checkout پیش از تأیید شروع پرداخت شکست بخورد، rollback از توکن مستقل و محدود استفاده می‌کند تا timeout یا قطع مرورگر پاک‌سازی را لغو نکند.
- عملیات آدرس، ارسال، پرداخت، پاک‌کردن، ویرایش/حذف/افزودن آیتم و ادغام مهمان نباید سبد `Locked` تازه را تغییر دهند؛ باید `409 BasketMutationInProgress` بدهند و timestamp قفل تغییر نکند.
- اجرای همزمان `SetPaymentMethod` یا `SetDeliveryMethod` در زمانی که checkout لاک کاربر را نگه داشته است، باید `409` قطعی (`BasketMutationInProgress`) برگرداند و هرگز به `500` کنترل‌نشده ختم نشود.
- اگر پایداری عملیات افزودن/ادغام قطعی انجام نشود (race/conflict)، API باید `409` قطعی (`BasketPersistenceConflict` / `BasketMergePersistenceConflict`) برگرداند و هرگز پاسخ موفقِ کاذب ندهد.
- اگر پایداری `Checkout` به‌خاطر race/conflict قابل‌بازیابی (duplicate-key / EF concurrency) دچار مشکل شود، API باید `409` قطعی (`BasketPersistenceConflict`) برگرداند و هرگز `500` کنترل‌نشده ندهد.
- timeout وابستگی‌های `Customer/Catalog` در checkout باید fail-fast و محدود باشد (timeout/retry محدود) تا زنجیره درخواست معطل یا loop نشود.
- اگر فراخوانی CustomerService با خطای downstream غیر از 404 شکست بخورد، checkout باید `customer_service_unavailable` برگرداند و نباید به‌صورت `CustomerProfileNotFound` گزارش شود.
- فلوهای login-then-cart-sync و checkout نباید در هر درخواست refresh اجباری مشتری را trigger کنند؛ وقتی snapshot کش‌شده مشتری موجود است، همگام‌سازی آدرس و checkout باید بدون latency ناشی از refresh Sepidar کامل شوند.
- فراخوانی تکراری `DELETE /v1/api/Me/Basket/Items/{itemId}` برای یک آیتم باید idempotent باشد و حذف موفق باید در رفرش فوری هم پایدار بماند.
- خواندن سبد باید متادیتای placeholder-only را ترمیم کند تا نام کالا فقط وابسته به hydrate دیرهنگام کلاینت نباشد.
- اگر CatalogService هنگام validate در checkout موقتاً unavailable شود، checkout نباید باعث حذف یا کاهش خودکار آیتم‌های سبد شود و باید پیش از ایجاد سفارش یا پرداخت با `503 CatalogValidationUnavailable` متوقف شود.
- اگر Catalog در validate/price فقط بخشی از اقلام checkout را برگرداند یا برای یک کالا ردیف‌های متناقض داشته باشد، checkout باید همان snapshot را non-authoritative در نظر بگیرد و نباید حذف/کاهش مبتنی بر موجودی را persist کند.

## سناریوهای عملیاتی
- سرویس با تنظیمات مورد انتظار `env` و `compose` بالا می‌آید.
- `Health endpoint` زیر بار نرمال پایدار می‌ماند.

## آخرین به‌روزرسانی
- 2026-10-03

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
