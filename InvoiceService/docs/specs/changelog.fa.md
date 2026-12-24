# InvoiceService Spec Changelog (فارسی)

## ۰.۴.۳۹ (۱۴۰۵/۰۷/۲۹)

- معین هدر رسیدهای POS که جریان فاکتور تأییدشده در SepidarDB می‌سازد اصلاح شد. `EnsureReceiptVoucherAsync` مقدار `RPA.ReceiptHeader.AccountSlRef` را برابر معین واریز POS (۱۰۷، موجودی کارت‌خوان) می‌گذاشت، در حالی که سند حسابداری روی معین دریافتنی (۱۱۷، حساب‌های دریافتنی تجاری) بستانکار می‌کند؛ وقتی مشتری از روی رسیدها سند را دوباره صادر یا تجمیع می‌کرد، سمت بستانکار روی موجودی کارت‌خوان می‌نشست. حالا هدر معین دریافتنی را دارد؛ مطابق رسیدهای اصلاح‌شدهٔ ۱۵ مهر ۱۴۰۵ ثامن‌دارو و قاعدهٔ جریان پیش‌فاکتور که معین هدر برابر معین بستانکار سند است. ردیف‌های بدهکار (معین POS و تفصیلی POS) و بستانکار (تفصیلی مشتری) بدون تغییرند. اسناد موجود بازنویسی نمی‌شوند.
- نسخهٔ metadata زمان اجرای InvoiceService به `1.0.128` افزایش یافت.

## ۰.۴.۳۸ (۱۴۰۵/۰۷/۲۸)

- خطای ۴۰۳ در `GET /v1/api/Receipt/ByQuotation/{quotationId}` برای Corevia Sync رفع شد (۲۵۸ بار روی ایتی‌پاژ، و حتی بعد از دادن scope برابر `invoices.read` به کلاینت `woosync-service` در Identity ادامه داشت). `ReceiptController` یک `[Authorize(Policy = "InvoiceWriteAccess")]` در سطح کلاس داشت و action هم `[Authorize(Policy = "InvoiceReadAccess")]` اضافه می‌کرد؛ ASP.NET Core همهٔ attributeهای `[Authorize]` را الزامی می‌داند، پس چک وضعیتِ فقط‌خواندنی scope نوشتن را هم می‌خواست که Sync ندارد. سیاست نوشتن حالا روی دو action از نوع `POST` (`BasedOnInvoice` و رسید مستقل) قرار دارد و `GET` فقط سیاست خواندن را می‌خواهد. دسترسی به endpointهای نوشتن بدون تغییر است.
- نسخهٔ metadata زمان اجرای InvoiceService به `1.0.127` افزایش یافت. build محلی روی ایستگاه نویسنده ممکن نیست (restore از Nexus خطای 401 می‌دهد)؛ build و تست در pipeline اجرا می‌شود.

## ۰.۴.۳۷ (۱۴۰۵/۰۷/۲۸)

- گزینهٔ اختیاری `QuotationReceiptFlow:SkipUnmappedGateways` (در Consul برابر `quotation-receipt-flow/skip-unmapped-gateways` و پیش‌فرض `false`) اضافه شد. وقتی `true` باشد، پیش‌فاکتور پرداخت‌شدهٔ Woo که توکن درگاهش در `QuotationReceiptFlow:Gateways` ورودی ندارد با لاگ information رد می‌شود و خطا نمی‌دهد؛ قبلاً خطا باعث می‌شد consumer رویداد همان رویداد را بی‌نهایت دوباره امتحان کند (برای سفارش‌های ترب‌پی ایتی‌پاژ صدها خط خطا در دقیقه). درگاهی که تنظیم شده ولی ارجاع حساب‌هایش نامعتبر است همچنان خطا می‌دهد و پیش‌فرض برای مشتری‌های دیگر همان رفتار fail-closed را نگه می‌دارد. ایتی‌پاژ آن را روشن می‌کند تا فقط درگاه سپ/سامان نگاشت‌شده رسید بگیرد.
- پوشش `WooQuotationReceiptHandlerTests` برای رفتار رد کردن و کلید در `appsettings.example.json` اضافه شد.
- نسخهٔ metadata زمان اجرای InvoiceService به `1.0.126` افزایش یافت. build محلی روی ایستگاه نویسنده ممکن نیست (restore از Nexus خطای 401 می‌دهد)؛ build و تست در pipeline اجرا می‌شود.

## ۰.۴.۳۶ (۱۴۰۵/۰۷/۲۷)

- خطای ساخت رسید مبتنی‌بر پیش‌فاکتور با پیام `Invalid column name 'AdditionFactorInBaseCurrencyVatEffective'` (و بقیهٔ نام‌های `AdditionFactor*` و `CustomerRealNameEn`) روی SepidarDB رفع شد. entity با نام `QuotationSnapshot` در `SepidarDbReceiptRepository.CreateBasedOnQuotationAsync` مستقیم خوانده می‌شود، ولی نام property هایش با ستون‌های واقعی `SLS.Quotation` فرق دارد؛ نام ستون‌ها حالا صریح نگاشت شد (`AdditionFactor_VatEffective`، `AdditionFactorInBaseCurrency_VatEffective`، `AdditionFactor_VatIneffective`، `AdditionFactorInBaseCurrency_VatIneffective`، `CustomerRealName_En`). SQL خام در `SepidarDbInvoiceRepository.LoadQuotationAsync` دیگر این ستون‌ها را alias نمی‌کند.
- نسخهٔ runtime سرویس Invoice به `1.0.125` افزایش یافت. build محلی روی ایستگاه نویسنده ممکن نیست (restore از Nexus خطای 401 می‌دهد)؛ build و تست در pipeline اجرا می‌شود.

## ۰.۴.۳۵ (۱۴۰۵/۰۷/۲۱)

- شماره‌گذاری اسناد سپیدار اصلاح شد: شمارهٔ کسب‌وکار فاکتور، رسید، تسویه و سند حسابداری مستقل از شناسهٔ کلید اصلی تخصیص می‌یابد. `Number` و `ReferenceNumber` سند حسابداری در توالی سال مالی و `DailyNumber` در توالی تاریخ کاری نرمال‌شده است؛ اسناد قبلی بازشماری نمی‌شوند.
- نسخهٔ runtime سرویس Invoice به `1.0.124` افزایش یافت.

## ۰.۴.۳۴ (۱۴۰۵/۰۷/۱۶)

- مرحلهٔ opt-in و idempotent تسویهٔ ماندهٔ فاکتور در SepidarDB بعد از رسید تاییدشده اضافه شد. شناسهٔ سرآیند و هر دو ردیف تسویه با `FMK.spGetNextId` و نام جدول/کلید اصلی همان ردیف ساخته می‌شود؛ `Number` نمایشی از شناسهٔ اصلی جدا می‌ماند.
- نسخهٔ runtime سرویس Invoice به `1.0.123` افزایش یافت.

## ۰.۴.۳۳ (۱۴۰۵/۰۷/۱۵)

- نشانگرهای رسید پیش‌فاکتور Woo حالا مقدارهای percent-encoded درگاه و تراکنش
  را پشتیبانی می‌کنند؛ handler پیش از تطبیق نگاشت درگاه و ذخیره شناسهٔ اصلی
  تراکنش به‌عنوان کد پیگیری رسید، آن‌ها را decode می‌کند. فلوی رسید همچنان
  opt-in است و درگاه بدون نگاشت fail-closed می‌ماند.
- نسخه runtime سرویس Invoice به `1.0.122` افزایش یافت.

## ۰.۴.۳۲ (۱۴۰۵/۰۷/۱۲)

- پردازش رسید پیش‌فاکتور Woo حالا برای ثبت رسید به نشانگر صریح پرداخت و نگاشت معتبر درگاه نیاز دارد و در صورت تنظیم می‌تواند شناسه تراکنش درگاه را اجباری کند. اگر شناسه تراکنش موجود باشد، به‌عنوان کد پیگیری رسید POS سپیدار ذخیره می‌شود. این فلو همچنان به‌صورت پیش‌فرض خاموش است.
- نسخه runtime سرویس Invoice به `1.0.121` افزایش یافت.

## ۰.۴.۳۱ (۱۴۰۵/۰۷/۱۰)

- همه مقدارهای تاریخ کسب‌وکار که InvoiceService از طریق `SepidarDB` برای فاکتور، رسید/draft/POS و سرآیند سند حسابداری رسید/فاکتور در سپیدار می‌نویسد به دقت روز تقویمی نرمال شد؛ `CreationDate` و `LastModificationDate` همچنان timestamp واقعی ثبت هستند.
- نسخه runtime سرویس Invoice به `1.0.120` افزایش یافت.

## ۰.۴.۳۰ (۱۴۰۵/۰۷/۱۰)

- نحوه‌ی ثبت پرداخت در `QuotationReceiptFlow` (`RPA.ReceiptPos` در مقابل `RPA.ReceiptDraft`) حالا کانفیگ‌محور، Consul-first، و بدون هاردکده: `QuotationReceiptFlowOptions.DefaultPaymentRegistrationMode` (سطح مشتری، پیش‌فرض `ReceiptPos`) و `GatewayReceiptAccountMapping.PaymentRegistrationMode` (override سطح هر gateway). فیلد `GatewayReceiptAccountMapping.BankAccountRef` با دو فیلد اختیاری مخصوص هر حالت جایگزین شد: `PosRef` (`ReceiptPos`) و `BankAccountRef` (`ReceiptDraft`)؛ `SepidarDbReceiptRepository.CreateBasedOnQuotationAsync` الان بر اساس حالت resolve‌شده شاخه می‌زنه، نه این‌که همیشه یه `ReceiptDraftEntity` بنویسه. برای دلیل کامل و سند واقعی ItPaj که این تغییر رو ایجاب کرد، `docs/specs/woo-quotation-receipt-flow.fa.md` بخش Stage 6 رو ببینید.
- یه باگ مرتبط هم از روی همین سند پیدا و رفع شد: `ReceiptHeader.AccountSlRef` از روی `gateway.BankAccountRef` (که هیچ‌وقت یه شناسه‌ی معتبر `RPA.BankAccount` نبود) هم توی `SepidarDbReceiptRepository` هم `SepidarDbPaymentNoticeAccountingRepository` ست می‌شد؛ این فیلد در واقع کد معین بستانکار رسیده، پس هر دو الان از `gateway.CreditAccountSLRef` استفاده می‌کنن.
- نسخه runtime سرویس Invoice به `1.0.119` افزایش یافت.

## ۰.۴.۲۹ (۱۴۰۵/۰۷/۰۲)

- رودمپ Feature 5 (ریپوی `corevia-sync` — ایجاد رسید بعد از موفقیت پیش‌فاکتور ووکامرس) نیاز به تضمین idempotency در سمت caller روی endpoint رسید مستقل داشت، چون یک caller که قابلیت retry داره (پایپ‌لاین sync) ممکنه بعد از گم‌کردن پاسخ یک فراخوانی واقعاً موفق، دوباره تلاش کنه. `POST /v1/api/Receipt` حالا یک فیلد اختیاری `IdempotencyKey` می‌پذیره؛ وقتی مقدار داشته باشه، `SepidarReceiptRepository.CreateStandaloneAsync` به‌جای `Guid.NewGuid()` تازه در هر فراخوانی، `Guid` رسید سپیدار رو به‌صورت قطعی از روی همین کلید می‌سازه — دقیقاً همون الگویی که `CreateBasedOnInvoiceAsync` خودش (`BuildReceiptGuid`) از قبل برای کلید پیش‌فرضش استفاده می‌کنه. نبودِ این فیلد یعنی رفتار قبلی (بدون idempotency) بدون تغییر می‌مونه (هیچ caller فعلی‌ای این فیلد رو نمی‌فرسته).
- در همین بررسی یک باگ از قبل موجود پیدا و رفع شد: `SepidarDbReceiptRepository.CreateStandaloneAsync` فقط لاگ می‌زد و ورودی رو بدون تغییر برمی‌گردوند — هیچ‌وقت چیزی توی سپیدار نمی‌نوشت، ولی موفقیت گزارش می‌داد. این با قانون خودِ `AGENTS.md` همین ریپو که مسیرهای نوشتنی پیاده‌سازی‌نشده باید `NotImplementedFeatureException` (۵۰۱) پرتاب کنن، نه این‌که ساکت موفق بشن، تناقض داشت. حالا این exception رو پرتاب می‌کنه؛ فقط `SepidarRest` (پروایدر پیش‌فرض) امروز واقعاً رسید مستقل می‌سازه.
- نسخه runtime سرویس Invoice به `1.0.118` افزایش یافت.

## ۰.۴.۲۸ (۱۴۰۵/۰۶/۲۶)

- فیکس هاردکد «اجبار `EventBus:ConsumerEnabled=false` زیر `SepidarRest`» (نسخه ۰.۴.۲۷) با یک قانون عمومی و کاملاً config-driven در کتابخانه‌های مشترک `MessagingProvider`/`EventBus` جایگزین شد: `RabbitMqOptions` حالا ردیابی می‌کند که آیا `RABBITMQ_HOST` اصلاً تنظیم شده یا نه. اگر هیچ‌وقت تنظیم نشده باشد، consumer و publisher EventBus صرف‌نظر از provider ساکت می‌مانند. اگر تنظیم شده ولی `RABBITMQ_USERNAME`/`RABBITMQ_PASSWORD` وجود نداشته باشد، حالا یک خطای صریح و واضح که سکرت ناقص را نام می‌برد لاگ می‌شود، به‌جای retry بی‌نهایت روی `localhost` یا broker بدون احراز هویت. این تغییر روی همه‌ی سرویس‌هایی که از این کتابخانه‌های مشترک استفاده می‌کنند یکسان اعمال می‌شود، نه فقط InvoiceService، و با قانون ثابت «فعال‌سازی یک قابلیت باید توسط تنظیمات واقعی‌اش هدایت شود، نه یک شاخه‌ی کد مخصوص provider» هم‌راستاست.
- تست رگرسیون دیگر لازم‌نبود `SepidarRestProvider_forces_eventbus_consumer_off_even_when_appsetting_enables_it` حذف شد (رفتار هاردکدی که قبلاً کد کرده بود reverted شده بود).
- نسخه runtime سرویس Invoice به `1.0.117` افزایش یافت.

## ۰.۴.۲۷ (۱۴۰۵/۰۶/۲۶)

- علت واقعی نیاز به RabbitMQ برای این دیپلوی برطرف شد: `EventBus:ConsumerEnabled` حالا صرف‌نظر از مقدار appsetting، وقتی provider فعال `SepidarRest` باشد، به‌صورت اجباری `false` می‌شود. تنها consumer موجود (`InvoiceApprovedReceiptHandler`) فقط رویدادهایی را دریافت می‌کند که توسط handler های CT منتشر می‌شوند، و خود CT فقط در حالت `SepidarDB` ثبت می‌شود؛ پس روی `SepidarRest` این consumer اصلاً چیزی برای دریافت نداشت و فقط هر ۱۰ ثانیه یک retry loop بی‌فایده با خطای `Connection refused` تولید می‌کرد. در نتیجه برای دیپلوی `SepidarRest` اصلاً نیازی به اعتبار RabbitMQ نیست.
- یک باگ preexisting و نامرتبط توی کامپایل `InvoiceService.Infrastructure.Tests` هم رفع شد (نبود پیاده‌سازی `IInvoiceRepository.RefreshAsync`/`IReceiptRepository.CreateStandaloneAsync` در fake ها، نبود `using` برای `PosServiceClient`/`ServiceClientsOptions`، نبود آرگومان `IOptions<InvoiceAccountingOptions>` در constructor، و یک `Task<HttpResponseMessage>` که به‌اشتباه داخل `Task.FromResult` پیچیده شده بود) تا پروژه‌ی تست دوباره build و اجرا شود (۲۷ از ۲۸ تست سبز؛ تنها شکست باقی‌مانده مربوط به قبل از این جلسه است و به یک کلید routing در توضیحات فاکتور نیاز دارد که تغییر ۱۴۰۵/۰۵/۱۷ اضافه کرده و تست هیچ‌وقت تنظیمش نکرده بود).
- نسخه runtime سرویس Invoice به `1.0.116` افزایش یافت.

## ۰.۴.۲۶

- منطق سند حسابداری رسید POS اصلاح شد: معین تسویه کارتخوان/بانک به‌همراه تفصیلی کارتخوان/بانک بدهکار و معین دریافتنی مشتری به‌همراه تفصیلی مشتری بستانکار می‌شود؛ هر دو ردیف سند باید تفصیلی صحیح داشته باشند.
- شرح سربرگ سند رسید و شرح هر دو ردیف بدهکار و بستانکار اکنون با یک متن یکسان فارسی ثبت می‌شود.

## ۰.۴.۲۵ (۱۴۰۵/۰۶/۲۶)

- علت واقعی قطع اتصال EventBus/RabbitMQ پیدا شد: علاوه بر نبود شبکه `messaging` (که در نسخه‌ی قبلی رفع شد)، کلید تنظیمات `RABBITMQ_HOST` هیچ‌جا (نه در `.env`، نه در Consul) تعریف نشده بود؛ در نتیجه `RabbitMqOptions.Host` روی مقدار پیش‌فرض کد یعنی `localhost` می‌ماند و اتصال از همان داخل کانتینر با `Connection refused` رد می‌شد. تمپلیت `RABBITMQ_HOST`/`RABBITMQ_PORT`/`RABBITMQ_USERNAME`/`RABBITMQ_PASSWORD` به `.env` اضافه شد (هم‌راستا با الگوی موجود در `RubikaBotService`).
- **نکته باز:** مقدار واقعی `RABBITMQ_PASSWORD` باید در Vault (`nikplus/online-shop/prd/invoice-service`) ثبت شود؛ نوشتن مستقیم secret روی Vault production توسط این عامل مسدود شد (به‌درستی، طبق سیاست ایمنی) و نیاز به تأیید/اجرای دستی توسط اپراتور دارد.
- نسخه runtime سرویس Invoice به `1.0.113` افزایش یافت.

## ۰.۴.۲۴ (۱۴۰۵/۰۶/۲۶)

- باگ عدم اتصال EventBus به RabbitMQ رفع شد: کانتینر `invoice-service` در `docker-compose.yml` فقط به شبکه‌های `services` و `data` وصل بود و شبکه‌ی `messaging` (همان شبکه‌ای که `rabbitmq` و `catalog-service` روی آن هستند) را نداشت. در نتیجه `EventBusConsumerHostedService` هر ۱۰ ثانیه با خطای `Connection refused` تلاش مجدد می‌کرد و مصرف رویدادهای صف (مثلاً order→invoice) کار نمی‌کرد. شبکه‌ی `messaging` به تنظیمات کانتینر اضافه شد (هم‌راستا با الگوی موجود در `CatalogService/docker-compose.yml`).
- نسخه runtime سرویس Invoice به `1.0.112` افزایش یافت.

## ۰.۴.۲۳ (۱۴۰۵/۰۶/۲۶)

- باگ کرش‌لوپ production رفع شد: فراخوانی `AddInvoiceCT` (Corevia Kit Change Tracking) از خارج شرط انتخاب provider به داخل شاخه `SepidarDB` منتقل شد. قبلاً این BackgroundService صرف‌نظر از provider همیشه فعال می‌شد؛ روی `srv-nikplus-155` که از `SepidarRest` استفاده می‌کند و SQL Server مخصوص CT ندارد، reader پس‌زمینه با کانکشن‌استرینگ خالی/نامعتبر کرش می‌کرد و چون `HostOptions.BackgroundServiceExceptionBehavior = StopHost` است، کل پروسه می‌مرد (RestartCount مشاهده‌شده: ۲۷۰۵+).
- جزئیات ریشه‌یابی و evidence تولید در [nikplus-sepidar-integration-incident-roadmap.fa.md](../../../docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.fa.md) ثبت شده است.
- نسخه runtime سرویس Invoice به `1.0.111` افزایش یافت.

## ۰.۴.۲۲ (۱۴۰۵/۰۶/۲۵)

- تایید رسید POS provider-aware شد: InvoiceService به‌جای hard-code کردن کد `00` SEP، نتیجه `IsSuccessful` تعیین‌شده توسط provider را مبنا قرار می‌دهد؛ بنابراین callback موفق ملت با کد `100` نیز پس از کنترل مبلغ و مرجع تراکنش رسید idempotent می‌سازد.
- نسخه runtime سرویس Invoice به `1.0.110` افزایش یافت.

## ۰.۴.۲۱ (۱۴۰۵/۰۶/۱۹)

- شروع Change Tracking در SQL Server idempotent شد؛ وقتی CT از قبل فعال است، سرویس دیگر `ALTER DATABASE ... SET CHANGE_TRACKING = ON` را دوباره اجرا نمی‌کند و با خطای SQL 5088 متوقف نمی‌شود.
- نسخه runtime سرویس Invoice به `1.0.108` افزایش یافت و provider نسخه `1.0.1` اکستنشن مستقل CT مصرف می‌شود.

[English](./changelog.md) | [فارسی](./changelog.fa.md)

## ۰.۴.۱۸ (۱۴۰۵/۰۵/۲۵)

- حسابداری رسید POS اصلاح شد تا دیگر رکورد انتقالی `RPA.PaymentHeader` ساخته نشود؛ رسید POS مستقیماً با بدهکار کردن معین دریافتنی فاکتور به‌همراه تفصیلی مشتری و بستانکار کردن معین صندوق/تسویه متصل به POS بدون تفصیلی مشتری ثبت می‌شود.
- پیش از ثبت سند رسید، نگاشت معین بانک/POS از داده‌های native سپیدار خوانده می‌شود و در صورت ابهام، سرویس به‌جای استفاده اشتباه از معین فاکتور، خطای صریح می‌دهد.
- نسخه runtime سرویس Invoice به `1.0.93` افزایش یافت.

## ۰.۴.۱۷ (۱۴۰۵/۰۵/۲۵)

- ثبت رسید تاییدشده مسیر POS اصلاح شد تا به‌جای draft حساب بانکی، رکورد `RPA.ReceiptPos` را با شناسه POS تنظیم‌شده در سپیدار بسازد.
- تنظیمات `InvoiceApproval:ReceiptPosRef` برای POS از `InvoiceApproval:ReceiptBankAccountRef` برای رسید مستقیم جدا شد.
- نسخه runtime سرویس Invoice به `1.0.92` افزایش یافت.

## 0.4.16 (۱۴۰۵/۰۵/۲۰)

- پشتیبانی از فهرست پوزهای اختصاصی هر مشتری به فرایند فاکتور اضافه شد. InvoiceService اکنون `DeviceCode` پوز انتخاب‌شده را به قرارداد فعلی callback پوز می‌فرستد، پوز پیش‌فرض را از `InvoiceApproval:PosDevices` resolve می‌کند و selectorهای `POS_DEVICE:<code>` یا `POS_TYPE:<type>` بدون ابهام را در توضیحات فاکتور پشتیبانی می‌کند.
- نسخه runtime سرویس Invoice به `1.0.76` افزایش یافت.

## Purpose
این نسخه فارسی بازبینی و یکپارچه‌سازی شده و به‌عنوان مرجع فارسی نگهداری می‌شود.

## 0.4.15 (۱۴۰۵/۰۵/۱۸)

- مسیر ثبت `BasedOnQuotation` در مدل `SepidarDB` اصلاح شد: سربرگ و اقلام پیش‌فاکتور به‌صورت کامل به فاکتور منتقل می‌شوند، شناسه‌ی پیش‌فاکتور با نوع صحیح resolve می‌شود، شناسه‌ی فاکتور و اقلام با `FMK.spGetNextId` ساخته می‌شوند، تراکنش سریالی و قفل برنامه‌ای اعمال شده و برای یک پیش‌فاکتور فاکتور تکراری ایجاد نمی‌شود. نسخه‌ی runtime به `1.0.72` افزایش یافت.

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
- 2026-08-07: routing مکانیزم تایید فاکتور بر اساس سه کلید داخل توضیحات (`PosAndPaymentGatewayKey`، `PosOnlyKey` و `ReceiptOnlyKey`) تثبیت شد؛ نبود هر سه کلید فقط صدور فاکتور را باقی می‌گذارد، و `ReceiptOnlyKey` رسید تاییدشده را بدون POS/درگاه ایجاد می‌کند تا CDC اعلامیه پرداخت و کسر حساب تفصیلی ادامه یابد.
- 2026-07-07: ورودی 0.4.13 اضافه شد: شروع پرداخت POS به endpoint موجود `/v1/api/pos/purchase/callback` منتقل شد، adapter متعلق به InvoiceService با callback token تصادفی و pending cache state اضافه شد، کلید runtime `INVOICE_BASE_URL` اضافه شد، و نسخه runtime به `1.0.47` افزایش یافت.
- 2026-07-06: ورودی 0.4.12 اضافه شد: idempotency تایید POS برای ترکیب فاکتور/request/transaction reference پایدار شد، parsing scope برای توکن‌های service با مقدار space-delimited سخت‌گیرانه‌تر شد، و نسخه runtime به `1.0.46` افزایش یافت.
- 2026-07-06: ورودی 0.4.11 اضافه شد: صدور اعلامیه پرداخت تا تایید امن POS به تعویق افتاد، scopeهای اختصاصی `pos.payment.start` و `invoice.payment.confirm` اعمال شدند، مبلغ و reference ترمینال اعتبارسنجی می‌شوند و نسخه runtime به `1.0.45` افزایش یافت.
- 2026-06-21: ورودی 0.4.10 به changelog انگلیسی اضافه شد: مصرف SepidarDB-only رویداد `PaymentNoticeApprovedIntegrationEvent` اضافه شد تا مانده حساب تفصیلی مشتری (`GNR.Party.CustomerRemaining`) با marker پایدار و idempotent برای هر اعلامیه پرداخت تاییدشده کاهش پیدا کند، و metadata نسخه runtime سرویس به `1.0.44` bump شد.
- 2026-06-21: ورودی 0.4.9 به changelog انگلیسی اضافه شد: انتشار `PaymentNoticeApprovedIntegrationEvent` مبتنی بر CDC برای insert اعلامیه پرداخت تاییدشده و گذار وضعیت `RPA.ReceiptHeader` به مقدار `InvoiceApproval:ReceiptApprovedStateRef` اضافه شد، mapping با entity type `ApprovedReceipt` و handler انتشار EventBus اضافه شد، و metadata نسخه runtime سرویس به `1.0.43` bump شد.
- 2026-06-19: ورودی 0.4.8 به changelog انگلیسی اضافه شد: انتشار `InvoiceApprovedIntegrationEvent` مبتنی بر CDC برای گذار وضعیت `SLS.Invoice` به مقادیر `InvoiceApproval:ApprovedStateRefs` اضافه شد، پروژه `InvoiceService.Contracts` و wiring مربوط به EventBus/RabbitMQ و mapping CDC اضافه شد، و metadata نسخه runtime سرویس به `1.0.40` bump شد.
- 2026-04-28: ورودی 0.4.7 به changelog انگلیسی اضافه شد: کلید fallback هویت یکتای فاکتورهای dedupe‌شده از `DateTime.Ticks` استفاده می‌کند و دیگر به member ناموجود `UtcTicks` وابسته نیست؛ بنابراین self-service و purchase-analysis فاکتور دوباره در CI کامپایل می‌شوند. metadata نسخه runtime سرویس هم به `1.0.37` bump شد.
- 2026-04-28: ورودی 0.4.6 به changelog انگلیسی اضافه شد: sort مربوط به dedupe cache فاکتورهای سپیدار اصلاح شد تا ordering عدد nullable `Number` کامپایل شود و self-service / purchase-analysis روی snapshot dedupe‌شده همچنان کار کنند؛ metadata نسخه runtime سرویس هم به `1.0.36` bump شد.
- 2026-04-28: ورودی 0.4.5 به changelog انگلیسی اضافه شد: قبل از paging و purchase-analysis، فاکتورهای cache‌شده‌ی تکراری از Sepidar dedupe می‌شوند تا `TotalCount` باد نکند، آیتم‌های صفحه اول در صفحات بعدی تکرار نشوند، و analysis یک snapshot را دوباره نشمارد؛ metadata نسخه runtime سرویس هم به `1.0.35` bump شد.
- 2026-04-23: ورودی 0.4.4 به changelog انگلیسی اضافه شد: refresh اجباری `fresh=true` از lookupهای `Me/Invoices` حذف شد تا self-service فاکتور به قرارداد cache-backed مربوط به `Customer/ByPhone` تکیه کند و در هر درخواست سراغ سپیدار نرود.
- 2026-04-15: ورودی 0.4.3 به changelog انگلیسی اضافه شد: re-sync عملیاتی کامل Runtime برای InvoiceService روی سرور هدف (اصلاح تزریق `CONSUL_HTTP_TOKEN`/`VAULT_TOKEN` در `.env` deploy شده، حذف کلیدهای حساس اشتباه از Consul شامل `redis-*` و `sqlserver-*` و کلید نامعتبر `service-auth-client-id`، سینک سکرت‌های canonical در Vault با کلیدهای `REDIS_*` و `SQLSERVER_*` به‌همراه `SERVICE_AUTH_CLIENT_SECRET`/`JWT_SECRET`/`CACHE_ENCRYPTION_KEY`، ثبت کلید config صحیح `service-auth/client-id` در Consul، و ثبت discovery canonical با `ServiceID=nikplus-prd-online-shop-invoice-service-5272` و health `passing`).
- 2026-04-15: ورودی 0.4.2 به changelog انگلیسی اضافه شد: migration runtime محلی InvoiceService به `.env` bootstrap-only، تکمیل `ServiceDiscovery:Services` برای `Sepidar/Identity/Customer/Order/Catalog`، تکمیل project referenceهای `ServiceDiscoveryExtension`، به‌روزرسانی CI برای inject کردن provider keyهای مشترک، و افزودن چک‌لیست runtime migration اختصاصی سرویس.
- 2026-04-12: ورودی 0.4.1 به changelog انگلیسی اضافه شد: مهاجرت بوت‌استرپ API به `ConfigLoaderExtension` و حفظ قرارداد discovery-first با fallback محیطی.
- 2026-04-08: حذف محتوای mirror انگلیسی از فایل فارسی و استانداردسازی ساختار فارسی.

## Ownership
- Platform Engineering
- scope رسمی `sepidar.invoices.write` به policy نوشتن InvoiceService اضافه شد تا کلاینت M2M خود سرویس بتواند فرایند فاکتور و رسید در مدل SepidarDB را اجرا کند.
- در تبدیل مستقیم پیش‌فاکتور در مدل SepidarDB، وقتی پیش‌فاکتور سفارش مبنا ندارد، `OrderRef` خالی می‌ماند تا خطای کلید خارجی `DST.Order` ایجاد نشود.
