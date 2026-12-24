[English](./market-payment-profile-decision-log.md)

# تصمیم‌های پرداخت، پروفایل و ثبت‌نام مارکت

## Purpose
این سند محل ثبت تصمیم‌های لازم قبل از پیاده‌سازی فلوی پرداخت، افزایش اعتبار، ثبت‌نام OTP و ویرایش پروفایل است.

## Scope
- ارتباط بین سرویس‌های Basket، Order، Payment، Invoice، Customer، Identity، OTP و Notification.
- نقاطی که قبل از اجرا نیاز به تصمیم معماری یا محصولی دارند.
- نتیجه هر بحث و اثر آن روی roadmap مارکت و UI.

## Prerequisites
- roadmap پرداخت/پروفایل مارکت و roadmap ماژول‌فرست قبل از تغییر decisionها خوانده شوند.
- outcome هر decision فقط بعد از تایید صریح در همین سند ثبت شود.

## Configuration
- secret، endpoint runtime یا credential خام در decision log ثبت نمی‌شود.
- لینک evidence باید به spec، roadmap یا test report سورسی اشاره کند.

## Decision Backlog

### DEC-001 - الگوی ارتباط بین سرویس‌ها در پرداخت
Status: Accepted for fast path

گزینه‌ها:
- Sync API مستقیم بین orchestrator و سرویس‌ها.
- Event/outbox برای مراحل بعد از پرداخت.
- مدل ترکیبی: sync برای redirect/result قطعی، event برای notification و reconciliation.

باید مشخص شود:
- مالک orchestration کدام سرویس است.
- timeout/retry هر تماس چیست.
- اگر InvoiceService موفق و Receipt fail شد، جبران یا retry چگونه انجام می‌شود.

تصمیم Phase 2:
- برای مسیر سریع، sync API برای create/update سفارش، start/verify پرداخت و ثبت invoice/receipt مجاز است.
- eventها برای notification و reconciliation بعد از نقطه موفقیت قطعی استفاده می‌شوند.
- سرویس orchestration مستقل در Phase 2 ایجاد نمی‌شود؛ بدهی ارتباطی در roadmap ماژول‌فرست باقی می‌ماند.
- evidence: [طراحی rule مشترک پرداخت مارکت](../specs/market-payment-profile-payment-rule.fa.md)

### DEC-002 - جلوگیری از پرداخت همزمان چند دستگاه
Status: Accepted for design; implementation pending

باید مشخص شود:
- کلید idempotency چیست: `basketId`, `orderId`, `paymentIntentId` یا ترکیبی.
- درگاه پرداخت دوم برای یک سفارش OrderService باز باید block شود یا همان intent قبلی برگردانده شود.
- وضعیت‌های نهایی immutable هستند یا امکان reconciliation دارند.

تصمیم Phase 2:
- checkout با `basketId` شروع می‌شود و باید به یک `orderId` و یک payment intent فعال برسد.
- payment intent اجرایی باید با `orderId + userId + non-terminal payment state` کنترل شود.
- top-up به کلید جدا مثل `topUpIntentId` نیاز دارد و نباید به basket وابسته شود.
- terminal stateها immutable هستند؛ reconciliation فقط evidence یا سند downstream کم‌شده را تکمیل می‌کند.
- evidence: [طراحی rule مشترک پرداخت مارکت](../specs/market-payment-profile-payment-rule.fa.md)

### DEC-003 - مدل وضعیت Basket/OrderService Order/Invoice
Status: Accepted for design; implementation pending

باید مشخص شود:
- checkout قبل از پرداخت سفارش در OrderService می‌سازد یا ابتدا فقط payment intent دارد.
- basket چه زمانی lock می‌شود.
- بعد از payment failed، basket قابل ویرایش می‌ماند یا snapshot سفارش ثبت‌شده در OrderService مرجع است.

تصمیم Phase 2:
- order قبل از redirect در OrderService ساخته یا reuse می‌شود.
- basket قبل از callهای خارجی lock می‌شود و guard چند دستگاه حفظ می‌شود.
- شکست پرداخت باید payment/order را failed کند ولی order ثبت‌شده برای نمایش و audit باقی بماند.
- evidence: [طراحی rule مشترک پرداخت مارکت](../specs/market-payment-profile-payment-rule.fa.md)

### DEC-004 - ترتیب ثبت Invoice و Receipt
Status: Accepted for design; implementation pending

قاعده پیشنهادی:
- بعد از برگشت موفق از درگاه، ابتدا Invoice ثبت شود.
- سپس Receipt در درخواست جداگانه به InvoiceService ثبت شود.
- اگر Receipt fail شد، payment موفق نباید گم شود و باید retry/evidence داشته باشد.

تصمیم Phase 2:
- همین ترتیب برای Phase 3/4 مبنا است.
- implementation فعلی PaymentService فقط invoice را صدا می‌زند و receipt gap فازهای بعدی است.
- evidence: [طراحی rule مشترک پرداخت مارکت](../specs/market-payment-profile-payment-rule.fa.md)

### DEC-005 - SMS موفقیت سفارش و افزایش اعتبار
Status: Open

باید مشخص شود:
- SMS داخل همین فاز پیاده‌سازی می‌شود یا به roadmap آینده می‌رود.
- trigger پیامک بعد از receipt موفق است یا invoice موفق.
- متن و template مالکیت NotificationService دارد یا محصول.

### DEC-006 - signup کاربر ناشناس بعد از OTP
Status: Open

باید مشخص شود:
- شماره تاییدشده OTP قبل از تکمیل signup چه identity موقتی دارد.
- چه اطلاعاتی برای شخص حقیقی اجباری است.
- تطبیق شماره جدید با مشتری موجود چگونه انجام می‌شود.

### DEC-007 - immutability نوع شخص حقیقی/حقوقی
Status: Proposed

قاعده پیشنهادی:
- نوع شخص در پروفایل نمایش داده می‌شود.
- نوع شخص برای کاربر قابل ویرایش نیست.
- شخص حقیقی نمی‌تواند از پروفایل به حقوقی تبدیل شود.
- شخص حقوقی نمی‌تواند از پروفایل به حقیقی تبدیل شود.

### DEC-008 - تثبیت سریع قبل از refactor ماژول‌فرست
Status: Proposed

قاعده پیشنهادی:
- برای بستن سریع پرداخت، پروفایل، افزایش اعتبار و signup، couplingهای موجود موقتاً پشت port/adapter نگه داشته می‌شوند.
- HTTP بین سرویس‌ها در مسیر سریع حذف کامل نمی‌شود، اما نباید coupling جدید مستقیم داخل لایه domain/application اضافه شود.
- orchestration فعلاً به شکل workflow سبک در همین scope انجام می‌شود و ایجاد سرویس orchestration مستقل به roadmap ماژول‌فرست منتقل می‌شود.
- بدهی فنی مسیر سریع باید به roadmap جداگانه [Market Module-First Communication Roadmap](../roadmaps/services/market-module-first-communication-roadmap.fa.md) لینک شود.
- این تصمیم موقتی است و نباید به عنوان معماری نهایی ApiExposer یا repoهای جدا تفسیر شود.

اثر روی roadmap:
- Phase 2A در roadmap پرداخت اضافه می‌شود تا port/adapter حداقلی برای stabilization ایجاد کند.
- اجرای business payment/profile سریع‌تر unblock می‌شود.
- refactor کامل communication، حذف shared و آماده‌سازی ApiExposer در roadmap جدا دنبال می‌شود.

## Run / Usage
قبل از اجرای هر فاز roadmap، decisionهای مرتبط باید از `Open` به `Accepted`, `Rejected`, `Deferred` یا `Superseded` تغییر کنند و لینک evidence در roadmap ثبت شود.

## Validation / Verification
- هر decision باید Status، گزینه‌ها و اثر روی roadmap داشته باشد.
- decisionهای Accepted باید فاز اجرایی یا spec متناظر داشته باشند.

## Troubleshooting
- اگر یک decision هنوز owner یا evidence ندارد، status آن `Open` یا `Proposed` باقی بماند.
- اگر outcome روی ترتیب Invoice/Receipt، idempotency یا immutable بودن نوع شخص اثر دارد، roadmap وابسته هم باید هم‌زمان به‌روزرسانی شود.

## Change Log
- 2026-06-16: ایجاد backlog اولیه تصمیم‌ها برای پرداخت، پروفایل و ثبت‌نام.

## Ownership
Product Engineering
