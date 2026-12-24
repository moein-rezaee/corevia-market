[English](./payment-platform-roadmap.md) | [Parent](./roadmap.fa.md)

# رودمپ مادر پلتفرم پرداخت مارکت

## Roadmap Links
- Parent: [نقطهٔ ورود Roadmapهای مارکت](./roadmap.fa.md)
- Children:
  - [Market Payment/Profile Roadmap](./market-payment-profile-roadmap.fa.md) — مالک قاعدهٔ کسب‌وکار پرداخت (checkout، افزایش اعتبار، ترتیب Invoice/Receipt، پیامک، UI نتیجهٔ پرداخت).
  - [Payment Service Repo Migration and IranTarakonesh Provider Roadmap](./services/payment-service-repo-migration-roadmap.fa.md) — مالک لایهٔ ریپو/زیرساخت/CI‌CD و پرووایدرهای پرداخت.
- Depends On: [Corevia Standards](http://gitlab.example.invalid/corevia/standards/-/blob/develop/README.fa.md)

## Endpoint / Definition of Done
- هر تغییری که از مسیر هرکدام از دو رودمپ فرزند وارد `PaymentService` می‌شود، به یک هدف نهایی واحد converge می‌کند: یک `PaymentService` مستقل و چندپرووایدره (Sep + IranTarakonesh) که دقیقاً همان قاعدهٔ کسب‌وکار تاییدشدهٔ مارکت (مالکیت رودمپ Payment/Profile) را — بدون افتراق رفتار بین پرووایدرها — سرویس می‌دهد.
- هیچ تصمیم یا تغییر در یکی از دو رودمپ فرزند، مفروضات ثبت‌شدهٔ دیگری را بدون لینک متقابل و به‌روزرسانی همین سند نقض نمی‌کند.
- این سند صرفاً هماهنگ‌کننده است و خودش هیچ فاز اجرایی مستقلی ندارد؛ اجرا همیشه در یکی از دو رودمپ فرزند انجام می‌شود.

## Purpose
از زمانی که ماهیت کار پرداخت به دو بخش کاملاً مجزا تقسیم شد — (۱) قاعدهٔ کسب‌وکار پرداخت (چه زمانی Invoice/Receipt ساخته شود، چه پیامکی ارسال شود، UI چه چیزی نشان دهد) و (۲) لایهٔ ریپو/زیرساخت/پرووایدر (`PaymentService` در کدام ریپو زندگی می‌کند، چه پرووایدرهایی دارد، CI/CD‌اش چگونه است) — این دو به‌درستی به دو رودمپ مستقل با decision log و ownership جدا تبدیل شدند (مطابق الگوی موجود `identity-service-mcp-roadmap` که خودش هم decision log مستقل از رودمپ اصلی مارکت دارد). این سند برای همین جداسازی ساخته شد: تا با وجود دو رودمپ و دو decision log مجزا، هدف نهاییِ مشترک هر دو گم نشود و هیچ‌کدام بدون اطلاع دیگری، فرضی دربارهٔ `PaymentService` را بشکند.

## Scope
- لینک‌دهی و هماهنگی بین رودمپ قاعدهٔ کسب‌وکار پرداخت و رودمپ ریپو/زیرساخت/پرووایدر.
- ثبت نقاطی که یک تصمیم در یکی از این دو رودمپ، روی فرض‌های دیگری اثر می‌گذارد (رجوع به بخش «نقاط تلاقی»).

خارج از scope:
- هیچ فاز اجرایی، decision backlog یا spec فنی مستقلی؛ همهٔ اینها در رودمپ‌های فرزند یا decision logهای مربوطه‌شان می‌مانند.

## Prerequisites
- هر دو رودمپ فرزند (Payment/Profile و Payment Service Repo Migration) قبل از تغییر این سند باید خوانده شوند.

## Configuration
- این سند values.yaml یا phase.values.yaml مستقل ندارد (مثل خودِ `roadmap.fa.md` ریشه)؛ فقط لینک و هماهنگی نگه می‌دارد.

## نقاط تلاقی (Cross-Cutting Concerns)
- **قرارداد `IPaymentGateway` / رفتار Verify:** هر تغییری که رودمپ Repo Migration در امضای `StartAsync`/`VerifyAsync` یا مدل idempotency بدهد، باید با فرض‌های ثبت‌شده در [market-payment-profile-payment-rule.fa.md](../specs/market-payment-profile-payment-rule.fa.md) (بخش Idempotency Alignment) چک شود.
- **ترتیب Invoice/Receipt و کارهای جانبی Post-Processing:** رودمپ Repo Migration وعده داده این رفتار را دست‌نخورده منتقل کند (فاز ۲ آن رودمپ)؛ هر انحراف باید همزمان در هر دو رودمپ ثبت شود.
- **مسیر Callback:** رودمپ Payment/Profile مقادیر `SEP_CALLBACK_URL`/`PAYMENT_RECEIPT_URL` را از Vault/env می‌خواند؛ الگوی مشابه برای Callback جدید IranTarakonesh (`payment.example.invalid/IranTarakonesh/Callback`) باید همین قاعده را رعایت کند، نه یک قرارداد جدا.
- **Cutover نهایی:** فاز ۸ رودمپ Repo Migration (حذف سورس از market) نباید قبل از این انجام شود که رودمپ Payment/Profile هیچ کار باز مرتبط با implementation فعلی `PaymentService` نداشته باشد؛ قبل از اجرای فاز ۸، وضعیت «باقی‌مانده» رودمپ Payment/Profile باید بررسی شود.

## Run / Usage
- برای قاعدهٔ کسب‌وکار پرداخت، افزایش اعتبار، ثبت‌نام و پروفایل: [market-payment-profile-roadmap.fa.md](./market-payment-profile-roadmap.fa.md)
- برای مهاجرت ریپوی PaymentService و افزودن پرووایدر IranTarakonesh: [payment-service-repo-migration-roadmap.fa.md](./services/payment-service-repo-migration-roadmap.fa.md)
- برای اسپک بیزنسی کامل پرووایدر IranTarakonesh: [payment-service-irantarakonesh-business-spec.fa.md](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-business-spec.fa.md)

## Validation / Verification
- هر دو لینک Children در دسترس و معتبرند.
- هیچ Cross-Cutting Concern جدیدی بدون ثبت در همین سند، فقط داخل یکی از رودمپ‌های فرزند اضافه نمی‌شود.

## Troubleshooting
- اگر یک تصمیم در رودمپ Repo Migration به رفتار قاعدهٔ کسب‌وکار پرداخت (Invoice/Receipt/SMS/idempotency) اثر گذاشت، آن اثر باید هم در «نقاط تلاقی» همین سند و هم در decision log مربوط به هر دو طرف ثبت شود.
- اگر این دو رودمپ در مورد یک فرض به‌ظاهر متناقض شدند، این سند مرجع تصمیم‌گیری نهایی نیست؛ باید یک DEC جدید در decision log مرتبط باز و اینجا لینک شود.

## Change Log
- 1405/06/23: ایجاد این رودمپ مادر بعد از جداسازی رسمی رودمپ ریپو/زیرساخت/پرووایدر (`payment-service-repo-migration-roadmap`) از رودمپ قاعدهٔ کسب‌وکار پرداخت (`market-payment-profile-roadmap`)، تا هدف مشترک هر دو گم نشود.

## Ownership
Platform Engineering, Product Engineering
