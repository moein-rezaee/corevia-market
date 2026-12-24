# InvoiceService Contracts Spec (فارسی)

قرارداد اصلاح‌شدهٔ Woo با مبنای پیش‌فاکتور در [اسپک بین‌سرویسی](../../../docs/specs/woo-quotation-receipt-flow.fa.md) است. ثبت رسید قابلیت مشترک با رفرنس **واقعیِ اختیاری** به فاکتور است: مسیر فاکتور/POS رفرنس واقعی خود را حفظ می‌کند و رسید پیش‌فاکتور هیچ رفرنس فاکتور ندارد. رویداد/رسید/سند حسابداری باید در تحویل تکراری و پردازش هم‌زمان ایدمپوتنت باشند. هر چهار رفرنس معین/تفصیلی بدهکار و بستانکار فلوی جدید فقط از تنظیمات معتبرِ Consul-first همان مشتری می‌آیند؛ نبود نگاشت خطای صریح است. نویسندهٔ مستقل و اشتباه `SepidarDB` برگردانده شد. فلوی جدید هنوز پیاده‌سازی یا فعال نشده است.

## شماره‌گذاری اسناد سپیدار
- `FMK.spGetNextId` فقط شناسهٔ کلید اصلی را تخصیص می‌دهد؛ شمارهٔ نمایشی سند را نمی‌سازد و خروجی آن نباید در `Number` کپی شود.
- شمارهٔ فاکتور، رسید و تسویهٔ طرف حساب مستقل از شناسه و در محدودهٔ سال مالی مربوط، با قفل برنامه‌ای وابسته به تراکنش برای سریال‌کردن نویسنده‌ها تخصیص می‌یابد.
- سند حسابداری، `Number` و `ReferenceNumber` را مستقل در توالی سال مالی می‌گیرد؛ `DailyNumber` نیز مستقل و در محدودهٔ تاریخ کاری نرمال‌شده تخصیص می‌یابد. `VoucherId` کلید اصلی است و فقط با `FMK.spGetNextId` ساخته می‌شود.
- در جریان اصلاح، شمارهٔ اسناد تاریخی بازشماری نمی‌شود. خطای ثبت باید قابل retry بماند و رسید/سند/تسویهٔ ناقص یا تکراری نسازد.

## بررسی فقط‌خواندنی رسید Sepidar01 (۲۰۲۶-۰۹-۲۳)

طبق تأیید مشتری، `Sepidar01` دیتابیس فعال سال مالی جاری و `Sepidar02` آرشیو سال‌های مالی گذشته است. نوشتن رسید مستقل فقط باید به دیتابیس فعالِ تنظیم‌شده انجام شود؛ آرشیو مقصد نوشتن یا پذیرش نیست. کوئری‌های فقط‌خواندنی روی `Sepidar01` وجود `RPA.ReceiptHeader`، `RPA.ReceiptDraft`، `GNR.Party` و `FMK.FiscalYear` را تأیید کردند. هر ۴۲۱۰ هدر رسید بانکی مشاهده‌شده (`Type=1` و `ItemType=8`) Draft داشت، جمع Draftها با `TotalAmount` برابر و `State=2` بود؛ در کل دیتابیس هیچ رسیدی با `State=0` نبود. هر ۴۶۲۵ Draft این شکل، حساب بانکی و مبلغ مثبت داشت و ارز/نرخ آن با Header برابر بود. روی `Guid` شاخص یکتا نیست؛ قفل‌گذاری و بازخوانی retry باید در سورس صریحاً تأیید شود. این بررسی فقط‌خواندنی پذیرش runtime نیست و تا پیاده‌سازی و راستی‌آزمایی، رفتار ۵۰۱ فعلی مرجع است.

[English](./contracts.md) | [فارسی](./contracts.fa.md)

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
- قرارداد routing اصلاح شد: کلیدهای `InvoiceApproval:PosAndPaymentGatewayKey`، `InvoiceApproval:PosOnlyKey` و `InvoiceApproval:ReceiptOnlyKey` باید در `Description` فاکتور بررسی شوند؛ نبود هر سه کلید کل مکانیزم را خاموش می‌کند، `ReceiptOnlyKey` بدون POS و درگاه رسید تاییدشده می‌سازد تا CT اعلامیه پرداخت و کسر حساب تفصیلی ادامه یابد، و دو حالت POS ثبت رسید را تا تایید موفق POS به تعویق می‌اندازند. InvoiceService در حالت POS مقدار `DeviceCode` پوز تنظیم‌شده را به `/v1/api/pos/purchase/callback` می‌فرستد.
- رسید تاییدشده مسیر POS باید با `InvoiceApproval:ReceiptPosRef` در `RPA.ReceiptPos` ثبت شود؛ `InvoiceApproval:ReceiptBankAccountRef` برای مسیر رسید مستقیم است.
- هر مشتری فهرست پوزهای قابل استفاده را به‌صورت ورودی‌های `{ Code, Type }` در `InvoiceApproval:PosDevices` و پوز پیش‌فرض را در `DefaultPosDeviceCode` تنظیم می‌کند. اگر چند پوز وجود داشته باشد، توضیحات فاکتور می‌تواند با `POS_DEVICE:<code>` یک پوز یا با `POS_TYPE:<type>` نوع پوز را انتخاب کند؛ بدون selector پوز پیش‌فرض استفاده می‌شود. اگر فقط یک پوز تنظیم شده باشد، همان خودکار استفاده می‌شود و selector اختیاری است. selector ناشناخته یا مبهم باعث توقف درخواست POS می‌شود و fallback انجام نمی‌شود.
- تایید callback پوز provider-aware است: provider مربوط به نوع پوز مقدار `IsSuccessful` را تعیین می‌کند و InvoiceService نباید کد موفقیت SEP (`00`) را برای پوزهای دیگر hard-code کند. در نتیجه پاسخ موفق ملت مانند `100` با وجود تفاوت کد، پس از اعتبارسنجی مبلغ و مرجع تراکنش همان جریان idempotent ایجاد رسید را طی می‌کند.
- مراحل اسنادی و حسابداری مشتری مستقل از `Description` فاکتور هستند و هیچ کلید یا marker مربوط به این مراحل نباید در توضیحات فاکتور ثبت شود. `Description` فقط برای انتخاب مسیر پرداخت/رسید (`RECEIPT_ONLY`، `POS_ONLY` یا مسیر پوز+درگاه) خوانده می‌شود.
- زنجیره‌ی اسنادی از زمان تأیید فاکتور به‌صورت وابسته اجرا می‌شود: ابتدا در صورت فعال بودن `InvoiceVoucher` سند حسابداری فاکتور ساخته می‌شود؛ سپس رسید دریافت ساخته می‌شود؛ سپس سند حسابداری همان رسید ساخته می‌شود؛ و CT رسید تاییدشده کسر از حساب تفصیلی مشتری را انجام می‌دهد. رسید POS فقط باید از `RPA.ReceiptHeader` به‌همراه `RPA.ReceiptPos` ساخته شود. سند رسید، معین صندوق/تسویه POS را با تفصیلی کارتخوان/بانک بدهکار و معین دریافتنی فاکتور را با تفصیلی مشتری بستانکار می‌کند؛ هر دو ردیف باید تفصیلی صحیح داشته باشند و نباید رکورد انتقالی `RPA.PaymentHeader` ایجاد شود. اعلامیه پرداخت هرگز سند فاکتور یا سند رسید را ایجاد نمی‌کند.
- `InvoiceAccounting:Stages` فقط سیاست مشتری برای مراحل اسنادی را مشخص می‌کند: Corevia شامل `InvoiceVoucher`، `ReceiptVoucher`، `PaymentNotice` و `DetailedAccountDeduction` است؛ Nikplus فاقد `InvoiceVoucher` و شامل سه مرحله‌ی دیگر است. ترتیب اجرای واقعی وابستگی‌ها ثابت است و با ترتیب درج کلیدها در `Description` ارتباطی ندارد.
- `InvoiceAccounting:StageModes` مالک اجرای هر مرحله را برای هر مشتری مشخص می‌کند: `CoreviaManaged`، `ExternalManaged`، `ExternalRequiredWait` و `Disabled`. تنظیم قدیمی `Stages` حفظ شده و مرحله‌ی فعالِ بدون mode صریح، `CoreviaManaged` محسوب می‌شود.
- در `CoreviaManaged` سیستم ما سند مرحله را می‌سازد؛ در `ExternalManaged` هرگز سند را نمی‌سازد و وجود سند خارجی را قبل از ادامه الزام می‌کند؛ در `ExternalRequiredWait` در نبود سند خارجی event با خطای قابل retry در صف می‌ماند؛ و در `Disabled` مرحله اجرا نمی‌شود.
- پیش از رسید دریافت، سند حسابداری رسید، اعلامیه پرداخت یا کسر تفصیلی، prerequisiteهای لازم بر اساس مالک مرحله کنترل می‌شوند. کسر تفصیلی فقط وقتی انجام می‌شود که `DetailedAccountDeduction=CoreviaManaged` باشد و در حالت مالکیت خارجی به سیستم مشتری واگذار می‌شود.
- هر مرحله قبل از اجرای مرحله‌ی بعد وجود پیش‌نیاز را کنترل می‌کند. نبود سند حسابداری فاکتور مانع ساخت سند حسابداری رسید و مانع اعلامیه پرداخت است؛ نبود سند حسابداری رسید مانع اعلامیه پرداخت است. کسر از `GNR.Party.CustomerRemaining` مرحله‌ی پایانی و اجباری پس از تایید پیش‌نیازهاست و به‌صورت idempotent انجام می‌شود.
- 2026-09-24: `POST /v1/api/Receipt` (رسید مستقل) یک فیلد اختیاری `IdempotencyKey` می‌پذیرد؛ در صورت ارسال، `Guid` رسید سپیدار به‌صورت قطعی از روی همین کلید (همان الگوی SHA-256 که مسیر `BasedOnInvoice` برای کلید پیش‌فرض خودش استفاده می‌کند) ساخته می‌شود تا فراخوانی مجدد یک رسید منطقی یکسان (مثلاً بعد از گم‌شدن پاسخ) رسید تکراری در سپیدار نسازد. نبودِ این فیلد یعنی رفتار قبلی (Guid تصادفی، بدون idempotency) بدون تغییر باقی می‌ماند — این فیلد افزودنی و اختیاری است. همچنین باگ رفع شد: پروایدر `SepidarDB` برای این مسیر فقط لاگ می‌زد و هیچ رسیدی نمی‌ساخت ولی موفق برمی‌گشت (نقض قانون `AGENTS.md` که مسیرهای پیاده‌سازی‌نشده باید ۵۰۱ برگردانند)؛ حالا صریحاً `501 Not Implemented` برمی‌گرداند.
- 2026-08-13: InvoiceService در درخواست `/v1/api/pos/purchase/callback` شناسه قطعی `RequestId` را می‌فرستد تا POS درخواست‌های تکراری را idempotent کند؛ pending payment و callback token همچنان پیش از فراخوانی POS ایجاد می‌شوند و adapter توکن opaque، مبلغ تاییدشده، کد موفقیت و reference تراکنش را اعتبارسنجی می‌کند.
- 2026-07-06: وب‌هوک تایید POS فقط توکن service متعلق به `pos-service` با scope برابر `invoice.payment.confirm` را می‌پذیرد. payload موفق باید `RequestId`، `InvoiceId`، مبلغ مثبت برابر مبلغ ثبت‌شده فاکتور و `TransactionReference` داشته باشد؛ نقش SuperAdmin یا scope عمومی `invoice.write` برای این مسیر مجاز نیست. ایجاد رسید برای ترکیب فاکتور، درخواست POS، و reference تراکنش idempotent است و callback تکراری نباید ردیف رسید تکراری بسازد.
- 2026-06-21: قرارداد مصرف `PaymentNoticeApprovedIntegrationEvent` اضافه شد: وقتی provider فعال `SepidarDB` باشد، InvoiceService باید اعلامیه پرداخت تاییدشده را به فاکتور، فاکتور را به `SLS.Invoice.CustomerPartyRef`، و مشتری را به حساب تفصیلی (`GNR.Party.DLRef`) resolve کند و مبلغ فاکتور را از `GNR.Party.CustomerRemaining` کم کند. این عملیات باید برای هر `RPA.ReceiptHeader.ReceiptHeaderId` idempotent باشد و marker آن در جدول Corevia-owned با نام `Corevia.InvoicePaymentNoticeAccountingApplied` ذخیره شود.
- 2026-06-21: قرارداد پیش‌نویس/تایید صریح شد: اگر `InvoiceApproval:CreateApprovedReceiptOnApproval=false` باشد، اعلامیه پرداخت با مقدار `InvoiceApproval:ReceiptDefaultStateRef` ثبت می‌شود و در زمان insert نباید `PaymentNoticeApprovedIntegrationEvent` منتشر کند؛ event فقط بعد از تغییر CDC به وضعیت تاییدشده منتشر می‌شود.
- 2026-06-21: قرارداد CT اعلامیه پرداخت تاییدشده: تغییرات `RPA.ReceiptHeader` با entity type `ApprovedReceipt` رصد می‌شود و فقط برای رسید Corevia با Guid قطعی `corevia-invoice-receipt-<invoice-id>` هنگام قرارگرفتن در `State=InvoiceApproval:ReceiptApprovedStateRef`، event `PaymentNoticeApprovedIntegrationEvent` از مسیر `IEventBus` منتشر می‌شود. رسیدهای native سپیدار وارد این workflow نمی‌شوند. شناسه‌های `ReceiptId` و `InvoiceId` در payload باید business id باشند.
- 2026-06-21: ساختار واقعی سپیدار از SQL Server داخل Docker خوانده شد: اعلامیه پرداخت روی `RPA.ReceiptHeader` و `RPA.ReceiptDraft` ثبت می‌شود و ستون وضعیت واقعی `RPA.ReceiptHeader.State` است. مقدار تاییدشده نمونه‌های واقعی `2` و مقدار پیش‌فرض/عدم‌تایید `1` است.
- 2026-06-20: گزینه `InvoiceApproval:CreateApprovedReceiptOnApproval` اضافه شد و مقدار پیش‌فرض آن `true` است. وقتی فعال باشد اعلامیه پرداخت خودکار با مقدار `InvoiceApproval:ReceiptApprovedStateRef` در `RPA.ReceiptHeader.State` ثبت می‌شود. وقتی گزینه `false` باشد مقدار `InvoiceApproval:ReceiptDefaultStateRef` روی همان ستون ثبت می‌شود.
- 2026-06-19: قرارداد ایجاد خودکار اعلامیه پرداخت اضافه شد: وقتی `InvoiceApproval:CreateReceiptOnApproval=true` باشد، InvoiceService باید `InvoiceApprovedIntegrationEvent` را consume کند، فاکتور ثبت‌شده را بخواند، و فقط در صورت نبود رکورد قبلی برای همان فاکتور در `TRS.Receipt` رکورد جدید ایجاد کند. شناسه رکوردهای جدید باید از `FMK.spGetNextId` گرفته شود و استفاده از `MAX(id) + 1` مجاز نیست. اجرای این مسیر به `InvoiceApproval:ReceiptBankAccountRef` معتبر و `EventBus:ConsumerEnabled=true` نیاز دارد.
- 2026-06-19: قرارداد CDC اضافه شد: تغییر `SLS.Invoice.StateRef` از هر وضعیت غیرتاییدشده به یکی از مقادیر `InvoiceApproval:ApprovedStateRefs` باید `InvoiceApprovedIntegrationEvent` را از مسیر `IEventBus` با event-auth منتشر کند. مقدار پیش‌فرض تایید `2` است و اگر نصب سپیدار مقدار دیگری دارد باید در runtime override شود. اگر ردیف `UpdateBefore` متناظر در batch نباشد، handler برای جلوگیری از event اشتباه publish نمی‌کند. شناسه‌های payload باید business id باشند، نه کلید خام سپیدار.
- 2026-04-28: هم‌راستاسازی با نسخه انگلیسی: `GET /v1/api/Me/Invoices` باید فقط فاکتورهای یکتا را page کند؛ ردیف‌های cache تکراری از Sepidar نباید `TotalCount` را باد کنند، نباید آیتم‌های صفحه اول را در همه صفحه‌ها تکرار کنند، و نباید پنجره‌های purchase-analysis را دوباره‌شماری کنند.
- 2026-04-23: هم‌راستاسازی با نسخه انگلیسی: `Me/Invoices` باید مشتری جاری را از قرارداد cache-backed مربوط به `Customer/ByPhone` resolve کند و در مسیر داغ درخواست refresh اجباری `fresh=true` نداشته باشد.
- 2026-04-08: حذف محتوای mirror انگلیسی از فایل فارسی و استانداردسازی ساختار فارسی.

## Ownership
- Platform Engineering
