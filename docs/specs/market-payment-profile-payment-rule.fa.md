[English](./market-payment-profile-payment-rule.md)

# طراحی rule مشترک پرداخت مارکت

## Purpose
این spec فاز ۲ roadmap پرداخت/پروفایل مارکت را می‌بندد. سند، audit فقط‌خواندنی فلوی فعلی پرداخت فروشگاه، مرز rule قابل استفاده مجدد، و alignment مربوط به orchestration و idempotency را قبل از اجرای checkout و افزایش اعتبار ثبت می‌کند.

## Scope
- داخل scope: طراحی rule پرداخت برای checkout مارکت و افزایش اعتبار، source referenceها، alignment وضعیت‌ها، کلیدهای idempotency، و handoff به Phase 2A/3/4.
- خارج از scope: فعال کردن checkout آنلاین، تغییر فلوی تست‌شده فروشگاه، اضافه کردن orchestration رسید، اضافه کردن API افزایش اعتبار، یا ایجاد سرویس orchestration مستقل.

## Source Audit
- `BasketService.Application/Features/Baskets/Commands/Checkout/CheckoutBasketCommandHandler.cs:54` اکنون `PaymentMethod.Online` را با `OnlinePaymentDisabled` رد می‌کند؛ بنابراین Phase 2 نباید ادعا کند checkout آنلاین همین حالا فعال است.
- `CheckoutBasketCommandHandler.cs:64` تا `:69` وقتی basket در وضعیت `Locked`، `CheckedOut` یا غیر از `Active` باشد checkout را block می‌کند؛ این guard فعلی چند دستگاه است.
- `CheckoutBasketCommandHandler.cs:322` تا `:329` قبل از callهای خارجی order/payment، basket را lock می‌کند.
- `CheckoutBasketCommandHandler.cs:370` به بعد قبل از شروع پرداخت آنلاین، سفارش OrderService را می‌سازد.
- `CheckoutBasketCommandHandler.cs:421` تا `:435` فقط بعد از ایجاد order، PaymentService را با `OrderId`، `Amount`، `Provider`، `ReturnUrl` و `CallbackUrl` صدا می‌زند.
- PaymentService نباید `CallbackUrl` checkout را به `SEP` forward کند؛ `RedirectUrl` پذیرنده سپ مقدار `SEP_CALLBACK_URL` متعلق به Vault/env است و پایان callback، خریدار را به `PAYMENT_RECEIPT_URL` متعلق به Vault/env redirect می‌کند.
- بر اساس مستند SEP، `RedirectUrl` در درخواست token ارسال می‌شود، طول آن حداکثر ۲۰۸۳ کاراکتر است، و توکن به‌صورت پیش‌فرض ۲۰ دقیقه اعتبار دارد؛ سرویس فعلی `TokenExpiryInMin` و `GetMethod=true` را ارسال/فعال نمی‌کند.
- بر اساس الزامات شاپرک، دامنه پذیرنده و IP خروجی سرویس باید نزد PSP/شاپرک ثبت و در تغییرات عملیاتی به‌روزرسانی شود؛ callback public باید HTTPS معتبر داشته باشد.
- `OrderService.Application/Features/Orders/Commands/Create/CreateOrderCommandHandler.cs:20` تا `:22` یک dedup map و lock درون‌حافظه‌ای با کلید `BasketId` و TTL بیست‌وچهار ساعته دارد.
- `CreateOrderCommandHandler.cs:41` تا `:66` برای `BasketId` تکراری، قبل یا داخل lock همان order قبلی را برمی‌گرداند.
- `PaymentService.Application/Features/Payments/Commands/Start/StartPaymentCommandHandler.cs` payment را در وضعیت `Created` می‌سازد، provider را صدا می‌زند و سپس آن را به `PendingVerification` می‌برد.
- `PaymentService.Application/Features/Payments/Commands/Verify/VerifyPaymentCommandHandler.cs:45` تا `:57` وضعیت `Succeeded` را idempotent می‌داند و اگر invoice کم باشد orchestration را retry می‌کند.
- `VerifyPaymentCommandHandler.cs:89` تا `:99` در موفقیت، payment را `Succeeded` می‌کند و Order/Invoice را به‌روزرسانی می‌کند.
- `VerifyPaymentCommandHandler.cs:100` تا `:120` در verify ناموفق، payment را `Failed` می‌کند و تلاش می‌کند order را `PaymentFailed` کند.
- `VerifyPaymentCommandHandler.cs:131` تا `:186` order را `Confirmed` می‌کند و invoice می‌سازد، اما اجازه نمی‌دهد خطای orchestration پرداخت موفق بانکی را fail کند.
- `InvoiceService.Api/Controllers/ReceiptController.cs` endpoint `POST /v1/api/Receipt/BasedOnInvoice` را دارد، ولی PaymentService امروز آن را صدا نمی‌زند.

## Shared Rule
rule قابل استفاده مجدد، lifecycle یک payment intent حول یک سند کسب‌وکاری است:

1. درخواست کسب‌وکاری validate شود و customer، مبلغ و business key مرجع resolve شود.
2. قبل از redirect به درگاه، order مرجع در OrderService ساخته یا reuse شود.
3. PaymentService payment مرتبط با `OrderId` و `UserId` درخواست‌دهنده را start کند.
4. redirect فقط بعد از رسیدن payment به `PendingVerification` انجام شود.
5. برگشت درگاه برای هر payment intent فقط یک‌بار از مسیر callback بک‌اند verify شود؛ verifyهای تکراری باید terminal state را بدون ایجاد سند downstream تکراری برگردانند.
6. در موفقیت، payment به `Succeeded` برود، order به `Confirmed` برود، invoice ساخته شود، و در فازهای اجرایی بعدی receipt در درخواست جداگانه InvoiceService ساخته شود.
7. در شکست، payment به `Failed` برود، اگر ممکن بود order به `PaymentFailed` برود، و order در OrderService برای نمایش/audit باقی بماند.

## Checkout Versus Top-up
- ورودی checkout از snapshot سبد می‌آید: itemها، address، delivery method، sale type، currency، stock و catalog validation.
- idempotency checkout از `basketId` شروع می‌شود و باید به یک `orderId` و یک payment intent فعال برسد.
- ورودی افزایش اعتبار از پروفایل می‌آید: مبلغ درخواستی، confirm، هویت user/customer و purpose افزایش اعتبار.
- top-up نباید به item محصول، stock، delivery method یا وضعیت basket وابسته باشد. با این حال باید سندی پشت OrderService داشته باشد تا invoice/receipt و audit پنل با همان rule جلو برود.
- هر دو flow start provider، callback/verify، terminal payment stateها، ترتیب invoice سپس receipt، و handoff notification/reconciliation را مشترک دارند.

## Orchestration Alignment
- مالک fast path: در Phase 2A/3/4 orchestration به شکل workflow سبک در مرز سرویس‌های موجود بماند؛ در Phase 2 سرویس orchestration جدید ایجاد نمی‌شود.
- callهای synchronous برای مراحل حساس redirect/result مجازند: create/update در OrderService، start/verify در PaymentService، invoice/receipt در InvoiceService.
- eventها برای notification و reconciliation بعد از نقطه موفقیت قطعی مناسب‌اند.
- پرداخت موفق بانکی نباید به خاطر خطای invoice، receipt یا notification به failed برگردد. این خطاها retry/evidence لازم دارند.
- ساخت receipt gap شناخته‌شده implementation فعلی است و به Phase 3/4 تعلق دارد، نه Phase 2.

## Idempotency Alignment
- business key در checkout: `basketId`.
- payment intent key در checkout: `orderId + userId + non-terminal payment state`؛ Phase 3 باید یا intent باز موجود را برگرداند یا redirect دوم به درگاه را block کند.
- business key در top-up: یک `topUpIntentId` آینده یا request id پایدار معادل، نه داده basket.
- وضعیت‌های نهایی `Succeeded`، `Failed`، `Cancelled` و `Expired` باید نتیجه user-facing immutable باشند؛ reconciliation می‌تواند evidence کم‌شده invoice/receipt را append کند ولی نباید payment موفق دیگری بسازد.
- dedup درون‌حافظه‌ای فعلی OrderService بر اساس `BasketId` مفید است، اما برای idempotency پایدار بعد از restart کافی نیست؛ Phase 3/4 باید کلید را durable کند یا limitation را صریح ثبت کند.

## Acceptance
- implementation فعلی فروشگاه/checkout در این فاز تغییر نکرده است؛ فقط documentation و roadmap evidence آپدیت شده‌اند.
- checkout مارکت و افزایش اعتبار هر دو می‌توانند از rule استفاده کنند، بدون اینکه top-up به فرض‌های item/basket وابسته شود.
- gapهای فعلی صریح‌اند: checkout آنلاین در BasketService غیرفعال است، PaymentService receipt را صدا نمی‌زند، و idempotency پایدار payment intent هنوز در فازهای implementation لازم است.

## Verification
- source review فقط‌خواندنی روی referenceهای BasketService، OrderService، PaymentService و InvoiceService انجام شد.
- در Phase 2 هیچ runtime code path تغییر نکرد.
- بعد از بستن roadmap، `corevia-run plan --pattern roadmap-phase.execute` باید Phase 2A را به عنوان فاز باز بعدی کشف کند.

## Change Log
- 2026-06-27: نکات مستند SEP/Shaparak درباره اعتبار توکن، سقف طول `RedirectUrl`، HTTPS، و ثبت دامنه/IP به rule پرداخت اضافه شد.
- 2026-06-27: rule مربوط به callback/receipt redirect متعلق به runtime اضافه شد: `SEP_CALLBACK_URL` و `PAYMENT_RECEIPT_URL` مقدارهای Vault/env هستند و URLهای request برای routing بانکی trusted نیستند.
- 2026-06-16: طراحی rule مشترک پرداخت و evidence مربوط به source audit فاز ۲ اضافه شد.

## Ownership
Product Engineering
