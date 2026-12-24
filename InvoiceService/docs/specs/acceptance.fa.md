# InvoiceService Acceptance Spec (فارسی)

پذیرش فلوی پیش‌فاکتور در [قرارداد بین‌سرویسی](../../../docs/specs/woo-quotation-receipt-flow.fa.md) جدا و باز است. تست‌های رگرسیون CT فاکتور/POS فعلی باید سبز بمانند؛ رسید پیش‌فاکتور نباید رفرنس فاکتور داشته باشد و نباید در هم‌بستگی CT مخصوص فاکتور بی‌صدا نادیده گرفته شود.
تحویل تکراری/هم‌زمان رویداد باید فقط یک رسید و یک سند حسابداری بسازد؛ retry از مرحلهٔ ناتمام ادامه دهد. رسید POS رفرنس فاکتور واقعی خود را نگه دارد. نبود یا نامعتبر بودن هرکدام از معین/تفصیلی بدهکار و بستانکار در تنظیمات Consul همان مشتری باید پیش از نوشتن فلوی جدید خطا دهد. این سناریوها هنوز راستی‌آزمایی نشده‌اند.

شرح هر پیش‌فاکتور ووکامرس باید از Sync نشانگرهای ساختاریافتهٔ `PAYMENT_CAPTURED:0|1` و `GATEWAY:<percent-encoded payment_method slug>` را پیش از متن انسانی داشته باشد؛ `TRANSACTION_ID:<percent-encoded transaction_id>` فقط وقتی پرداخت ثبت شده اضافه می‌شود. سفارش پرداخت‌نشده همچنان `GATEWAY` دارد تا OrderService واسط تنظیم‌شده را ثبت کند، اما InvoiceService باید با `PAYMENT_CAPTURED:0` از ساخت رسید صرف‌نظر کند. سفارش پرداخت‌شده باید هر دو مقدار را پیش از تطبیق نگاشت درگاه و ذخیره شناسهٔ اصلی تراکنش decode کند. نشانگر درگاه مفقود یا بدون نگاشت باید fail-closed بماند. پذیرش runtime سرتاسری هنوز انجام نشده است.

[English](./acceptance.md) | [فارسی](./acceptance.fa.md)

## Purpose
این نسخه فارسی بازبینی و یکپارچه‌سازی شده و به‌عنوان مرجع فارسی نگهداری می‌شود.

## Scope
- ارائه خلاصه فارسی از هدف و کاربرد سند
- ارجاع مستقیم به نسخه انگلیسی برای جزئیات کامل فنی

## پذیرش شماره‌گذاری اسناد سپیدار
- هر مسیر نوشتن سپیدار، کلید اصلی را با `FMK.spGetNextId` و شمارهٔ کسب‌وکار را جداگانه تخصیص می‌دهد؛ `Number`، `ReferenceNumber` و `DailyNumber` سند حسابداری هرگز از `VoucherId` کپی نمی‌شوند.
- نوشتن‌های هم‌زمان Corevia در یک محدودهٔ شماره‌گذاری شمارهٔ کسب‌وکار تکراری نمی‌گیرند؛ `DailyNumber` برای یک تاریخ کاری نرمال‌شده متمایز است.
- retry وب‌هوک موفق POS حداکثر یک رسید، یک سند رسید و یک تسویه می‌سازد؛ شماره‌های تاریخی را تغییر نمی‌دهد و ماندهٔ فاکتور را فقط پس از پرداخت موفق تأییدشده صفر می‌کند.

## Prerequisites
- آشنایی با ساختار مونو‌ریپو
- دسترسی به نسخه انگلیسی سند متناظر

## Configuration
- اصطلاحات و کلیدها مطابق قراردادهای پروژه حفظ می‌شوند.
- نام‌ها و قراردادهای فنی بدون تغییر در ترجمه نگه داشته می‌شوند.
- در مسیر POS، `InvoiceApproval:PosDevices` فهرست `{ Code, Type }` پوزهای هر مشتری و `DefaultPosDeviceCode` پوز پیش‌فرض را مشخص می‌کند؛ `POS_DEVICE:<code>` و `POS_TYPE:<type>` در توضیحات فاکتور فقط برای انتخاب مقصد POS استفاده می‌شوند.
- نتیجه موفق callback بر اساس `IsSuccessful` تعیین‌شده توسط provider همان نوع پوز معتبر است؛ InvoiceService نباید کد `00` مربوط به SEP را برای پوز ملت یا providerهای دیگر الزام کند. مبلغ و مرجع تراکنش همچنان باید معتبر و منطبق باشند.
- در رسید تاییدشده حاصل از POS، `InvoiceApproval:ReceiptPosRef` باید به شناسه POS معتبر سپیدار اشاره کند و رکورد در `RPA.ReceiptPos` ساخته می‌شود؛ `InvoiceApproval:ReceiptBankAccountRef` فقط برای رسید مستقیم استفاده می‌شود.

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
- سناریوی کلیدهای توضیحات اصلاح شد: نبود هر سه کلید `PosAndPaymentGatewayKey`، `PosOnlyKey` و `ReceiptOnlyKey` فقط صدور فاکتور را باقی می‌گذارد؛ `ReceiptOnlyKey` باید بدون POS و درگاه رسید تاییدشده بسازد و CT اعلامیه پرداخت و حسابداری کسر از حساب تفصیلی را ادامه دهد.
- مسیر ثبت رسید POS اصلاح شد تا به‌جای `RPA.ReceiptDraft`، رکورد `RPA.ReceiptPos` با POS انتخاب‌شده بسازد؛ رسید مستقیم همچنان از حساب بانکی استفاده می‌کند.
- تمام فیلدهای کسب‌وکار `Date` که InvoiceService از طریق provider `SepidarDB` برای فاکتور، رسید/draft/POS و سرآیند سند حسابداری رسید/فاکتور می‌نویسد، مقدار روز تقویمی (`DateTime.Date` با ساعت `00:00:00`) دارند. `CreationDate` و `LastModificationDate` همچنان timestamp واقعی ثبت می‌مانند.
- 2026-09-24: دو فراخوانی `POST /v1/api/Receipt` (رسید مستقل) با یک `IdempotencyKey` یکسان باید به یک `Guid` قطعی یکسان در سپیدار resolve بشن؛ دو فراخوانی بدون `IdempotencyKey` (یا با کلید متفاوت) لازم نیست این‌طور باشن و رفتار قبل از این تغییر (هرکدوم Guid تصادفی خودشون) رو دارن. همچنین `POST /v1/api/Receipt` روی یک استقرار با provider `SepidarDB` باید `501 Not Implemented` برگردونه، نه `201 Created` بدون این‌که واقعاً رسیدی جایی نوشته بشه.
- 2026-07-07: InvoiceService برای شروع پرداخت POS باید endpoint موجود `/v1/api/pos/purchase/callback` را با توکن M2M خودش صدا بزند و callback URL opaque خودش را بفرستد. نبود `INVOICE_BASE_URL` باید خطای صریح بدهد، callback با token نامعتبر یا منقضی رد می‌شود، و callback تکراری بعد از تکمیل نباید رسید دیگری بسازد.
- 2026-07-06: مصرف event تایید فاکتور پیش از callback POS نباید اعلامیه پرداخت بسازد. callback با توکن نامعتبر، client دیگر، scope ناقص، reference خالی یا مبلغ ناسازگار رد می‌شود و callback معتبر اعلامیه پرداخت را به‌صورت idempotent ایجاد می‌کند. تکرار callback با همان `RequestId`، `InvoiceId` و `TransactionReference` نباید رسید سپیدار دیگری بسازد.
- 2026-06-21: سناریوی پذیرش مصرف event تایید اعلامیه پرداخت اضافه شد: وقتی provider فعال `SepidarDB` باشد، replay همان `PaymentNoticeApprovedIntegrationEvent` برای همان `ReceiptId` نباید مانده مشتری را دوباره کم کند، و اجرای موفق باید با transaction سریالایز، app lock اختصاصی receipt، و marker پایدار Corevia انجام شود.
- شرط پذیرش draft صریح است: وقتی `InvoiceApproval:CreateApprovedReceiptOnApproval=false` باشد، insert خودکار با `InvoiceApproval:ReceiptDefaultStateRef` انجام می‌شود و تا وقتی CT بعدا مقدار فعلی را تاییدشده نخواند نباید `PaymentNoticeApprovedIntegrationEvent` منتشر شود.
- سناریوی پذیرش CT اعلامیه پرداخت تاییدشده: insert یا update در `RPA.ReceiptHeader` با مقدار فعلی `State=InvoiceApproval:ReceiptApprovedStateRef` باید `PaymentNoticeApprovedIntegrationEvent` منتشر کند؛ handler به before image وابسته نیست.
- 2026-06-21: سناریوی پذیرش با schema واقعی اصلاح شد: به‌صورت پیش‌فرض اعلامیه پرداخت خودکار باید `RPA.ReceiptHeader.State=2` بگیرد و اگر `InvoiceApproval:CreateApprovedReceiptOnApproval=false` باشد باید `RPA.ReceiptHeader.State=1` یا مقدار override شده `InvoiceApproval:ReceiptDefaultStateRef` ثبت شود.
- 2026-06-19: سناریوی پذیرش اعلامیه پرداخت اضافه شد: مصرف `InvoiceApprovedIntegrationEvent` باید برای فاکتور تاییدشده یک `TRS.Receipt` و حداقل یک `TRS.ReceiptDraft` ایجاد کند، replay همان event نباید رکورد تکراری بسازد، شناسه‌ها باید از `FMK.spGetNextId` گرفته شوند، و نبود `InvoiceApproval:ReceiptBankAccountRef` باید قبل از نوشتن در سپیدار خطای صریح بدهد.
- سناریوی پذیرش CT فاکتور: وقتی `CT:Enabled=true` باشد، مقدار فعلی تاییدشده `SLS.Invoice.StateRef` باعث انتشار `InvoiceApprovedIntegrationEvent` از مسیر `IEventBus.PublishAsync` می‌شود.
- 2026-04-28: هم‌راستاسازی با نسخه انگلیسی: اگر cache سپیدار برای یک فاکتور چند ردیف تکراری داشته باشد، `GET /v1/api/Me/Invoices` باید `TotalCount` یکتای درست برگرداند، صفحه‌های شماره‌دار نباید آیتم‌های صفحه اول را تکرار کنند، و purchase-analysis نباید همان snapshot تکراری را دوباره بشمارد.
- 2026-04-23: هم‌راستاسازی با نسخه انگلیسی: `Me/Invoices` نباید برای هر درخواست `fresh=true` را اجبار کند و در صورت وجود snapshot کش‌شده مشتری باید بدون latency ناشی از refresh سپیدار کامل شود.
- 2026-04-08: حذف محتوای mirror انگلیسی از فایل فارسی و استانداردسازی ساختار فارسی.

## Ownership
- Platform Engineering
