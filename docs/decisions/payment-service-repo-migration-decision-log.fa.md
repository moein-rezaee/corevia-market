[English](./payment-service-repo-migration-decision-log.md)

# تصمیم‌های مهاجرت ریپوی Payment و پرووایدر IranTarakonesh

## Purpose
این سند محل ثبت تصمیم‌های معماری/محصولی است که قبل و حین طراحی [رودمپ مهاجرت ریپوی PaymentService و افزودن پرووایدر IranTarakonesh](../roadmaps/services/payment-service-repo-migration-roadmap.fa.md) گرفته شدند، تا این تصمیم‌ها فقط داخل متن رودمپ گم نمانند و قابل ارجاع/بازبینی باشند.

## Scope
- نام‌گذاری و هویت ریپوی جدید `corevia-payment`.
- مدل احراز هویت و شبکهٔ Callback ورودی پرووایدر IranTarakonesh.
- عمق تست End-to-End فاز ۷ رودمپ.
- مرزهای امنیتی/خارج‌از‌دامنهٔ این مهاجرت (returnUrl، حذف زودهنگام سورس market، محل نگهداری secretها).

## Prerequisites
- رودمپ مهاجرت باید قبل از تغییر این تصمیم‌ها خوانده شود.
- outcome هر تصمیم فقط بعد از تایید صریح کاربر در همین سند ثبت می‌شود.

## Configuration
- هیچ secret، credential خام یا مقدار AccessKey/client_secret داخل این سند ذخیره نمی‌شود.
- لینک evidence باید به رودمپ، spec یا مستند مرجع سورسی اشاره کند.

## Decision Backlog

### DEC-001 - نام‌گذاری ریپوی جدید Payment
Status: Accepted

گزینه‌ها:
- استخراج regex قوانین از `service-repo.provision.values.schema.yaml` و انطباق دقیق با الگوی اجراشدهٔ `catalog.yaml`.

تصمیم:
- `service.slug: payment`
- ریپوی لوکال: `../corevia-payment`
- مسیر گیت‌لب: `corevia/payment` (گروه `corevia`، بدون تکرار برند طبق قاعدهٔ نام‌گذاری Corevia)
- evidence: [service-repo.provision](../../../standards/patterns/service-repo.provision/README.fa.md)، [catalog.yaml](../../../bridge/values/service-repos/catalog.yaml)

### DEC-002 - سناریوی Callback IranTarakonesh (سرور-به-سرور، بدون بازگشت مرورگر)
Status: Accepted

گزینه‌ها:
- حالت اول: بعد از پرداخت، مرورگر مشتری به سایت ما برمی‌گردد (نیازمند پارامتر `returnUrl` که در دو سند مرجع IranTarakonesh مستند نشده).
- حالت دوم: فقط یک Callback سرور-به-سرور از IranTarakonesh به ما زده می‌شود و ما بعدش هر کاری لازم باشد انجام می‌دهیم.

تصمیم:
- سناریوی نیاز فعلی، حالت دوم است. پیاده‌سازی `returnUrl` صراحتاً خارج از دامنهٔ این رودمپ است (رجوع به Out of Scope رودمپ).
- evidence: گفتگوی طراحی رودمپ؛ [payment-service-irantarakonesh-business-spec.fa.md](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-business-spec.fa.md) (بخش Out of Scope و BR-03)؛ [payment-service-irantarakonesh-integration.fa.md](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-integration.fa.md)

### DEC-003 - عدم نیاز به Identity Server برای اندپوینت Callback
Status: Accepted

گزینه‌ها:
- استفاده از Policy مبتنی بر JWT هویت کورویا (مثل اندپوینت‌های `Start`/`Verify`).
- یک شناسهٔ مشترک ثابت (Shared Secret) که فقط بین ما و IranTarakonesh رد و بدل می‌شود، مستقل از Identity Server کورویا.

تصمیم:
- اندپوینت `Callback/IranTarakonesh` مثل الگوی موجود `Callback/Sep`، `AllowAnonymous` است و با یک Shared Secret احراز هویت می‌شود، نه Policy هویت کورویا. بالا آوردن یک Identity Server اختصاصی برای این اندپوینت لازم نیست.
- evidence: بررسی کد `PaymentController.SepCallback` در `PaymentService.Api`.

### DEC-004 - دامنهٔ عمومی Callback
Status: Accepted

گزینه‌ها:
- `payment.example.invalid/IranTarakonesh/Callback` (ساب‌دامین مستقل)
- `example.invalid/Payment/IranTarakonesh/Callback` (path روی دامنهٔ روت)

تصمیم:
- `payment.example.invalid/IranTarakonesh/Callback` انتخاب شد؛ چون با کانونشن ساب‌دامین‌محور موجود (مثل `proxmox.example.invalid`) هم‌خط است، یک Router/Cert مستقل توی Traefik می‌گیرد و با روت داخلی موجود `Callback/{Provider}` در `PaymentController` هم‌راستاست.
- evidence: گفتگوی طراحی رودمپ.

### DEC-005 - مسیر شبکه‌ای Callback فقط از سرور ۱۵۷
Status: Accepted

تصمیم:
- Callback ورودی IranTarakonesh فقط باید از طریق سرور ۱۵۷ (IP سفید/ثابت نزد IranTarakonesh) در دسترس باشد. سرور ۱۵۵ یا هر سرور دیگری برای این مسیر استفاده نمی‌شود.
- evidence: گفتگوی طراحی رودمپ.

### DEC-006 - حذف سورس PaymentService از market فقط بعد از تایید End-to-End
Status: Accepted

تصمیم:
- حذف سورس `PaymentService` از `corevia-market` (فاز ۸ رودمپ) به‌عنوان یک اقدام غیرقابل بازگشت، نیازمند تصمیم/تایید جدا است و فقط بعد از پاس‌شدن فاز ۷ (End-to-End) انجام می‌شود؛ طبق `update_policy.requires_decision` در values رودمپ.
- evidence: [payment-service-repo-migration-roadmap.values.yaml](../../.corevia/operations/payment-service-repo-migration-roadmap.values.yaml)

### DEC-007 - عمق تست End-to-End فاز ۷: فقط اندپوینت Callback
Status: Accepted

گزینه‌ها:
- فقط اندپوینت Callback را تست کنیم (بدون نیاز به بالا آوردن Identity Server)؛ یک `refNum` واقعی مستقیماً از API تست IranTarakonesh گرفته می‌شود و به‌صورت دستی/harness به یک Payment آزمایشی نسبت داده می‌شود، سپس Callback به اندپوینت جدید زده می‌شود.
- کل زنجیره از `Start` (که Policy JWT دارد) تا `Verify` را واقعی تست کنیم؛ این نیازمند بالا آوردن Identity Server هم هست.

تصمیم:
- برای فاز ۷ این رودمپ، فقط اندپوینت Callback تست می‌شود؛ بالا آوردن Identity Server لازم نیست. تست کامل زنجیرهٔ `Start` تا `Verify` (که نیاز به Identity دارد) به یک تلاش جداگانه (خارج از این رودمپ یا فاز آیندهٔ آن) موکول می‌شود.
- evidence: تایید کاربر در گفتگوی طراحی رودمپ.

### DEC-008 - قرارداد نام‌گذاری Consul/Vault برای secretهای IranTarakonesh
Status: Superseded by DEC-013

گزینه‌ها:
- ساخت یک مسیر Vault/Consul کاملاً جدید و مستقل برای IranTarakonesh.
- استفاده از همان مسیر موجود و زندهٔ `PaymentService` (`nikplus/online-shop/prd/payment-service`، طبق `PaymentService/README.fa.md` و `PaymentService/docs/RUNTIME_MIGRATION_CHECKLIST.md`) با افزودن کلیدهای جدید هم‌سبک با الگوی موجود `SEP_*`.

تصمیم (Superseded — رجوع به DEC-013):
- ~~از همان مسیر موجود `nikplus/online-shop/prd/payment-service` استفاده می‌شود (نه مسیر جدا)~~ — این بخش با DEC-013 جایگزین شد، چون `corevia-payment`/IranTarakonesh مالِ نیک‌پلاس نیست و نباید زیر namespace مشتری نیک‌پلاس بیاید.
- کلیدهای زیر (نام‌ها هنوز معتبرند، فقط مسیر پایه طبق DEC-013 عوض شده) با پیشوند `IRANTARAKONESH_` و هم‌سبک با کلیدهای موجود `SEP_*`:
  - `IRANTARAKONESH_CLIENT_ID`
  - `IRANTARAKONESH_CLIENT_SECRET`
  - `IRANTARAKONESH_ACCESS_KEY_INVOICE` (AccessKey سرویس صدور فاکتور)
  - `IRANTARAKONESH_ACCESS_KEY_REPORT` (Access-Key سرویس گزارش‌گیری تراکنش‌ها — طبق قرارداد فنی، مستقل از AccessKey بالا)
  - `IRANTARAKONESH_MERCHANT_CODE`
  - `IRANTARAKONESH_CALLBACK_SHARED_SECRET` (شناسهٔ مشترکی که ما به IranTarakonesh می‌دهیم تا Callback ورودی را با آن احراز هویت کند)
  - `IRANTARAKONESH_BASE_URL` (پیش‌فرض عملیاتی: `https://apigateway.example.invalid`)
  - `IRANTARAKONESH_TEST_URL` (پیش‌فرض تست: `https://test.example.invalid`)
- این کلیدها فقط از Vault/env بارگذاری می‌شوند؛ هیچ مقداری در appsettings، Consul (که برای config غیرحساس است، نه secret) یا کد کامیت‌شده قرار نمی‌گیرد — دقیقاً هم‌قانون با `SEP_TERMINAL_ID`/`SEP_CALLBACK_URL` موجود.
- evidence: `PaymentService/README.fa.md` (بلوک env متغیرهای Sep)، `PaymentService/docs/RUNTIME_MIGRATION_CHECKLIST.md`، `market/CustomerService/docs/specs/contracts.fa.md` (بخش Naming Contract که همین قاعدهٔ `{customer}/{project}/{environment}/{service}` را برای سرویس دیگر تأیید می‌کند)، [payment-service-irantarakonesh-integration.fa.md](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-integration.fa.md) (بخش Auth Model Summary).

### DEC-009 - سازگاری دامنهٔ عمومی Callback با الگوی موجود
Status: Accepted (1405/06/24، تایید صریح کاربر)

یافتهٔ اولیه (طبق DEC-014 دیگر موضوعیت ندارد):
- در DEC-004، دامنهٔ `payment.example.invalid/IranTarakonesh/Callback` انتخاب شد.
- سرویس Sep موجود از دامنهٔ خودِ مشتری استفاده می‌کند (`SEP_CALLBACK_URL=https://nikplusco.com/v1/api/Payment/Callback/Sep`)، که این سوال را مطرح کرد که آیا IranTarakonesh هم باید همین الگو را دنبال کند.
- **این مقایسه دیگر معتبر نیست**: طبق DEC-014، `corevia-payment` سرویس نیک‌پلاس نیست و هیچ دلیلی ندارد زیر `nikplusco.com` باشد. تنها گزینهٔ واقعی، دامنهٔ خودِ Corevia است.

تصمیم:
- دامنهٔ عمومی Callback: `payment.example.invalid`.
- اندپوینت کامل: `https://payment.example.invalid/v1/api/Payment/Callback/IranTarakonesh` (شکل مسیر مطابق اندپوینت موجود Sep، یعنی `v1/api/Payment/Callback/{Provider}`، نه ترتیب اولیهٔ DEC-004 یعنی `/IranTarakonesh/Callback`).
- مسیر روتینگ: DNS عمومی (`payment.example.invalid` → `198.51.100.157`، رکورد A روی ArvanCloud) → همان Traefik HTTPS ingress کانونیک روی `vpn-01` (طبق `vpn-traefik-ingress-migration-roadmap.md` از قبل تنها ingress عمومی فعال و Completed) → `corevia-payment` روی سرور ۱۵۵ (`198.51.100.155:5283`)، با `path_prefix: /v1/api/Payment/Callback/IranTarakonesh` محدود شده تا فقط همین یک اندپوینت از طریق این route عمومی در دسترس باشد، نه کل API.
- این دقیقاً همان معماری‌ای است که برای `vault.example.invalid`/`consul.example.invalid` از قبل استفاده می‌شود (DNS عمومی → Traefik روی vpn-01 → یک backend روی سرور ۱۵۵)؛ بازاستفاده شده، نه از نو طراحی شده.
- این تصمیم باید **قبل از اجرای فاز ۶** به `Accepted` تغییر کند؛ فاز ۶ نباید بدون بستن این DEC شروع شود.

### DEC-010 - استراتژی Rollback فاز ۶ و فاز ۸
Status: Accepted

تصمیم:
- **Rollback فاز ۶ (Callback و Expose شبکه):** چون مسیر Callback از طریق Traefik source-driven تعریف می‌شود (نه ادیت دستی سرور)، rollback یعنی حذف/غیرفعال‌کردن همان route از فایل values مربوطه و اعمال مجدد؛ این کار نیازی به تغییر کد یا ری‌دیپلوی سرویس ندارد. هم‌زمان، غیرفعال‌کردن `provider = 2` در سطح انتخاب پرووایدر (فاز ۵) از صدور فاکتور جدید با IranTarakonesh جلوگیری می‌کند تا تراکنش جدیدی به این مسیر هدایت نشود.
- **Rollback فاز ۸ (Cutover):** روتینگ Gateway/Ocelot که در فاز ۸ به‌سمت `corevia-payment` تغییر می‌کند، باید به‌شکلی پیاده‌سازی شود که یک `git revert`/تغییر مقدار ساده به مسیر قبلی (`corevia-market`) برگردد. طبق DEC-006، سورس `PaymentService` در `corevia-market` تا پاس‌شدن کامل فاز ۷ حذف نمی‌شود؛ این یعنی یک دورهٔ فیض (grace period) بعد از فاز ۷ هم باید قبل از حذف نهایی سورس در نظر گرفته شود تا rollback فاز ۸ همچنان ممکن باشد.
- evidence: [payment-service-repo-migration-roadmap.fa.md](../roadmaps/services/payment-service-repo-migration-roadmap.fa.md) فازهای ۶ و ۸؛ DEC-006.

### DEC-011 - ایزولیشن Deploy روی سرور ۱۵۵ بدون تداخل با PaymentService موجود
Status: Accepted

یافته: سرور ۱۵۵ همان `srv-nikplus-155` است — سرور اپلیکیشن production نیک‌پلاس که همهٔ سرویس‌های `market` (از جمله `PaymentService` فعلی) رویش deploy می‌شوند (طبق `bridge/values/vpn/vpn-01-srv-nikplus-155-*.yaml` و job واقعی `deploy:payment-service` در `market/.gitlab-ci.yml`). این سرور **کاملاً متفاوت** از سرور ۱۵۷ است (که فقط مسیر شبکهٔ Callback IranTarakonesh از طریق Traefik/vpn-01 را حل می‌کند — رجوع به جدول Server Reference در رودمپ).

یافتهٔ فنی دقیق از `PaymentService/docker-compose.yml` و job `deploy:payment-service`:
- ایمیج فعلی: `nexus.example.invalid:8083/payment-service:$PAYMENT_APP_VERSION`
- نام کانتینر فعلی: `payment-service`
- پورت هاست فعلی: `5273:5273`
- مسیر deploy روی سرور ۱۵۵: `~/workspace/services/prod/payment-service/`
- شبکه‌های Docker مشترک: `services`, `data` (external)

تصمیم:
- `corevia-payment` روی همان سرور ۱۵۵ (کنار سرویس‌های دیگر مارکت) deploy می‌شود، نه سرور جدا.
- namespace کاملاً مجزا برای جلوگیری از تداخل با نسخهٔ موجود:
  - نام ایمیج: `corevia-payment` (نه `payment-service`) — یعنی `nexus.example.invalid:8083/corevia-payment:$VERSION`.
  - نام کانتینر: `corevia-payment` (نه `payment-service`).
  - مسیر deploy روی سرور ۱۵۵: `~/workspace/services/prod/corevia-payment/` (پوشهٔ مجزا از `.../payment-service/` موجود).
  - در طول دورهٔ همزیستی (قبل از فاز ۸)، پورت هاست باید متفاوت از `5273` باشد (مثلاً یک پورت موقت تست) تا هیچ‌وقت دو کانتینر هم‌زمان روی یک پورت bind نشوند؛ سوییچ نهایی پورت/روتینگ فقط در فاز ۸ و از طریق Gateway انجام می‌شود، نه با تغییر پورت production.
  - ~~همان شبکه‌های `services`/`data` مشترک استفاده می‌شوند (چون `corevia-payment` هنوز باید با `OrderService`/`InvoiceService`/`CustomerService`/`NotificationService` روی همان هاست صحبت کند)~~ — طبق DEC-014 منسوخ شد: `corevia-payment` سرویس نیک‌پلاس نیست و نیازی به اشتراک منطقی با سرویس‌های نیک‌پلاس ندارد. همچنان می‌تواند روی سرور ۱۵۵ deploy شود (فیزیکاً)، اما به‌عنوان stack کاملاً مجزا؛ اتصال به شبکهٔ `services`/`data` فقط در صورت نیاز واقعی سرویس‌های «کورویا کلاب» به یکدیگر برقرار می‌شود، نه برای صحبت با سرویس‌های نیک‌پلاس.
- evidence: `PaymentService/docker-compose.yml`، `market/.gitlab-ci.yml` (jobهای `build:payment-service`/`deploy:payment-service`)، `bridge/values/vpn/vpn-01-srv-nikplus-155-*.yaml`.

### DEC-012 - قرارداد CI/CD، Image و Versioning مستقل برای corevia-payment
Status: Accepted

تصمیم:
- `corevia-payment` pipeline مستقل خودش را دارد (فاز ۴)، ولی الگوی build/push/deploy را از همان jobهای موجود `build:payment-service`/`deploy:payment-service` در `market/.gitlab-ci.yml` کپی می‌کند، با تغییر نام‌ها طبق DEC-011 (`corevia-payment` به‌جای `payment-service`).
- Versioning: از همان الگوی موجود `PAYMENT_APP_VERSION` در فایل `.env` سرویس استفاده می‌شود؛ برای `corevia-payment` کلید معادل (مثلاً `PAYMENT_APP_VERSION` همان، چون فایل `.env` هم مهاجرت می‌کند) نگه‌داشته می‌شود تا اسکریپت‌های deploy موجود بدون تغییر منطق کار کنند.
- Registry: همان `nexus.example.invalid:8083` (ثبت‌شده و در حال کار)، فقط با نام ایمیج جدید `corevia-payment`.
- evidence: `market/.gitlab-ci.yml` خطوط ۱۹۸۶ به بعد (`build:payment-service`)، ۲۰۲۶ به بعد (`deploy:payment-service`).

### DEC-013 - namespace مستقل Vault/Consul: `corevia/club` (به‌جای مسیر مشتری نیک‌پلاس)
Status: Accepted

یافتهٔ جدید (طبق توضیح صریح کاربر):
- Vault و Consul سرویس **first/مرکزی** هستند: تنظیمات و secretهای هر مشتری برای هر محیط از همین‌ها خوانده می‌شود، طبق قاعدهٔ موجود `{customer}/{project}/{environment}/{service-slug}` (نمونهٔ واقعی: `nikplus/online-shop/prd/payment-service`, Consul prefix؛ و `kv/nikplus/online-shop/prd/payment-service`, Vault secret path — از `PaymentService/README.fa.md` و `CustomerService/docs/specs/contracts.fa.md`).
- `corevia-payment` مالِ مشتری نیک‌پلاس نیست؛ اولین سرویس یک پروژهٔ مستقل به نام **«کورویا کلاب» (Corevia Club)** است که با پیمنت شروع شده و قرار است سرویس‌های دیگری هم بعداً به همین namespace اضافه شوند. پس هرگز نباید کلیدهای IranTarakonesh/`corevia-payment` زیر مسیر `nikplus/...` قرار بگیرند (تداخل مستقیم با تنظیمات پیمنت نیک‌پلاس).

گزینه‌ها:
- Namespace کاملاً جدید و مستقل، هم‌ساختار با قاعدهٔ موجود اما با بخش `{customer}` برابر `corevia` و `{project}` برابر `club` (نه یک مشتری واقعی مثل نیک‌پلاس، بلکه پروژهٔ داخلی/پلتفرمی کورویا).
- استفاده از یک namespace عمومی‌تر (`corevia/platform`) برای هر سرویس مستقل کورویا، نه مخصوص این پروژه.

تصمیم:
- namespace جدید: **`corevia/club`** (تایید صریح کاربر: «همون چیزی که گفتم corevia/club هم راستا باشه با قواعد اسم گذاری و مسیر گذاری توی والت و کانسل»).
- Consul prefix: `corevia/club/prd/payment-service` (هم‌الگو با `nikplus/online-shop/prd/payment-service` موجود؛ بدون پیشوند اضافه، مطابق قاعدهٔ Consul).
- Vault secret path: `kv/corevia/club/prd/payment-service` (هم‌الگو با `kv/nikplus/online-shop/prd/payment-service` موجود؛ همان mount عمومی `kv/`، فقط پوشهٔ `customer` جدید — نیازی به mount جدید Vault نیست).
- کلیدهای `IRANTARAKONESH_*` فهرست‌شده در DEC-008 دقیقاً همان اسم‌ها را حفظ می‌کنند؛ فقط base path‌شان از `nikplus/online-shop/prd/payment-service` به `corevia/club/prd/payment-service` تغییر کرد.
- چون طبق گفتهٔ کاربر سرویس‌های دیگری هم بعداً به `corevia/club` اضافه می‌شوند، بخش `{service-slug}` همیشه صریح نگه داشته می‌شود (مثلاً `.../prd/payment-service`) تا افزودن سرویس بعدی نیازی به تغییر ساختار namespace نداشته باشد.
- evidence: تایید صریح کاربر در گفتگوی طراحی رودمپ؛ `CustomerService/docs/specs/contracts.fa.md` (Consul prefix `nikplus/online-shop/prd/customer-service`, Vault secret path `nikplus/online-shop/prd/customer-service`)؛ `PaymentService/README.fa.md` سطر ۹۶، ۱۲۰-۱۲۱ (`CONFIG_CENTER_PREFIX`, Consul prefix, Vault path واقعی `kv/nikplus/...`).

### DEC-014 - corevia-payment اولین سرویس پروژهٔ مستقل «کورویا کلاب» است، نه ادامه/جایگزین سرویس واقعی نیک‌پلاس
Status: تا حدی Superseded توسط DEC-018 (فرض «دو کدبیس کاملاً جدا» اشتباه بود — یک سرویس واحد با تنظیمات سفارشی به‌ازای هر پروژه؛ بخش ایزولیشن config/namespace/داده همچنان معتبر است)

یافتهٔ جدید (طبق توضیح صریح کاربر، تصحیح‌کنندهٔ فرض‌های قبلی DEC-011 و فازهای ۴/۸):
- تصور اولیهٔ این رودمپ این بود که `corevia-payment` در نهایت جایگزین سرویس واقعی `PaymentService` نیک‌پلاس می‌شود (طبق فاز ۸ / Cutover) و تا آن زمان باید با دیتابیس و سرویس‌های نیک‌پلاس (OrderService، CustomerService، ...) هم‌زیستی کند.
- کاربر تصریح کرد: پروژهٔ نیک‌پلاس یک «شاپ کامل برای یک مشتری دیگر» است و کاملاً جداست. `corevia-payment` اولین سرویس یک **پروژهٔ کاملاً جدید و مستقل به نام «کورویا کلاب»** است که الان راه‌اندازی می‌شود؛ با دیتابیس خالی خودش، بدون هیچ وابستگی/اشتراک با namespace یا سرویس‌های نیک‌پلاس.

تصمیم:
- `corevia-payment` **هیچ‌وقت** جایگزین سرویس واقعی نیک‌پلاس نمی‌شود و ترافیک واقعی نیک‌پلاس به آن منتقل نخواهد شد.
- **فاز ۸ (Cutover و کنار گذاشتن نسخهٔ Market) کاملاً خارج از Scope شد** و اجرا نمی‌شود؛ سورس `PaymentService` داخل `corevia-market` برای همیشه به همان شکل برای نیک‌پلاس باقی می‌ماند (طبق تایید صریح کاربر: «فاز ۸/Cutover خارج از موضوع شد»).
- تمام تنظیمات `corevia-payment` — نه فقط کلیدهای IranTarakonesh — از همان ابتدا زیر namespace مستقل `corevia/club/prd/payment-service` می‌روند (نه `nikplus/online-shop/prd/payment-service`)؛ این namespace برای تمام سرویس‌های آینده‌ای که به پروژهٔ «کورویا کلاب» اضافه می‌شوند هم به کار می‌رود. این بخش DEC-013 را گسترش می‌دهد (آنجا فقط کلیدهای IranTarakonesh را پوشش می‌داد؛ الان کل config).
- DEC-011 باید بازبینی شود: فرض «اشتراک شبکهٔ `services`/`data` چون باید با OrderService/CustomerService نیک‌پلاس صحبت کند» دیگر معتبر نیست؛ `corevia-payment` روی همان سرور ۱۵۵ (فیزیکی) deploy می‌شود اما به‌عنوان stack کاملاً مجزا و بدون نیاز منطقی به سرویس‌های نیک‌پلاس.
- evidence: تایید صریح کاربر در گفتگوی طراحی رودمپ.

### DEC-015 - فاز ۴ در سطح اثبات مکانیزم CI/CD/Deploy کامل حساب شد؛ «healthy» کامل موکول به فاز ۵/۶
Status: Accepted

یافته: بعد از اجرای واقعی فاز ۴ (build:payment → push → transfer → deploy روی سرور ۱۵۵)، کانتینر `corevia-payment` بالا آمد ولی روی health check کرش کرد؛ لاگ واقعی: `System.ArgumentException: JWT secret is not configured. Set JWT_SECRET environment variable`. دلیل این نیست که مکانیزم CI/CD/deploy مشکل دارد — تمام مراحل (build، push به Nexus، انتقال ایمیج به سرور ۱۵۵ با کلید اختصاصی، بالا آمدن کانتینر روی پورت ۵۲۸۳ بدون تماس با `payment-service`) واقعاً و کامل کار کردند. مشکل این است که `.env` طبق قانون no-raw-secrets خالی است (`JWT_SECRET=`، دیتابیس Postgres تنظیم‌نشده) و برنامه بدون این مقادیر بالا نمی‌آید.

تصمیم:
- فاز ۴ در همین سطح **Complete** حساب می‌شود: هدف فاز ۴ اثبات مستقل‌بودن CI/CD و ایزولاسیون deploy از `payment-service` بود، نه آماده‌بودن کامل اجرایی برنامه.
- تامین `JWT_SECRET` واقعی (و بعداً اتصال Postgres واقعی) — طبق تایید کاربر — به فاز ۵/۶ موکول می‌شود، جایی که namespace واقعی `corevia/club` هم برای اولین بار populate می‌شود.
- evidence: تایید صریح کاربر («فعلا همینجا متوقف شو، فاز ۴ رو همین سطح تمام‌شده حساب کن»)؛ خروجی واقعی `docker logs corevia-payment` روی سرور ۱۵۵.

**به‌روزرسانی (بعد از ادامهٔ کار طبق تایید کاربر «هر گزینه ادامه بده اول»): «healthy» کامل هم همین جلسه محقق شد.**
با ساخت namespace واقعی `corevia/club` توی Vault (mount جدید KV v2، از طریق pattern جدید `vault-kv-secret.reconcile` که چون در بریج وجود نداشت، طبق دستور کاربر ساخته شد)، نوشتن `JWT_SECRET`/`POSTGRES_USER`/`POSTGRES_PASSWORD`/`PAYMENT_POSTGRES_DB` واقعی در آن، افزودن یک کانتینر Postgres مستقل به `docker-compose.yml`، و رفع چند باگ واقعی (تداخل نام متغیر `$REGISTRY` بین build/deploy، آدرس اشتباه registry برای ایمیج postgres، و مهم‌تر از همه یک باگ ظریف در کد C#: مقدار خالی `POSTGRES_HOST=` در `.env` باعث می‌شد عملگر `??` در کد فعال نشود — چون فقط روی `null` کار می‌کند، نه رشتهٔ خالی) — کانتینر `corevia-payment` واقعاً و کامل healthy شد:
`{"status":"healthy","timestamp":"..."}` روی `http://127.0.0.1:5283/health`، در کنار `payment-service` موجود که ۱۱ روز است دست‌نخورده روی ۵۲۷۳ کار می‌کند.

### DEC-016 - `PaymentService.Mcp` یک sibling کنار `PaymentService.Api` است، نه wrapper دور آن
Status: Accepted

تصمیم:
- `PaymentService.Mcp` فقط به `PaymentService.Application` و `PaymentService.Infrastructure` رفرنس دارد و هرگز به `PaymentService.Api` رفرنس نمی‌دهد — دقیقاً هر عملیاتی که کنترلرهای REST صدا می‌زنند، همان MediatR command/query را مستقیم از لایهٔ Application صدا می‌زند.
- این مرز هم با بررسی دستی `dotnet list ... reference` و هم با جاب جدید CI (`validate:payment-mcp-boundary`) که هر رفرنس به `PaymentService.Api` را fail می‌کند، enforce شده.
- evidence: `PaymentService.Mcp/PaymentService.Mcp.csproj`، `.gitlab-ci.yml`ی `corevia-payment`.

### DEC-017 - دسترسی MCP نیازمند scope صریح خودش است؛ scopeهای API به‌خودی‌خود آن را نمی‌دهند
Status: Accepted

Context: مشابه قانون `apiGrantDoesNotImplyMcp: true` سرویس Identity — این سوال بود که آیا داشتن scope عادی API (`payment.self`/`payment.write`) به‌طور خودکار دسترسی ابزار MCP معادلش را هم می‌دهد یا MCP باید grant جدا داشته باشد.

تصمیم:
- هر ابزار `PaymentService.Mcp` به scope مستقل `payment.mcp.*` خودش نیاز دارد (`payment.mcp.self.read`، `payment.mcp.self.write`، `payment.mcp.verify.sensitive`، `payment.mcp.admin.read`، `payment.mcp.admin.sensitive`)، مستقل از `payment.self`/`payment.write` چک می‌شود. نقش `SuperAdmin` همیشه short-circuit می‌کند.
- عملاً یعنی Identity Server باید این پنج scope جدید را صریحاً صادر کند؛ تا آن زمان هر فراخوانی MCP با `insufficient_scope` fail-closed می‌شود — این عمدی است، نه یک گپ برای دور زدن.
- evidence: `PaymentMcpExecutionContextResolver.cs`، `corevia-payment/.corevia/mcp/payment-service.yaml`، تست دستی stdio.

### DEC-018 - `corevia-payment` و `PaymentService` نیک‌پلاس در واقع یک سرویس هستند (با پرووایدر/تنظیمات سفارشی به‌ازای هر پروژه)؛ این فرض DEC-014 را که آن‌ها را دو سرویس کاملاً جدا می‌دانست، تصحیح می‌کند؛ سورس محلی مارکت به نفع ایمیج منتشرشدهٔ ریپوی مستقل کنار گذاشته می‌شود

Status: Accepted

Context: DEC-014 فرض کرده بود `corevia-payment` و `PaymentService` داخل `corevia-market` دو کدبیس کاملاً جدا و بی‌ربط‌اند که فقط اسم مشترک دارند، و به همین دلیل سورس `PaymentService` را برای همیشه داخل `corevia-market` نگه داشت (فاز ۸ کاملاً خارج از Scope). کاربر الان تصریح کرد این فرض اشتباه بوده: **این یک سرویس واحد است**، که با پرووایدرها و تنظیمات سفارشی به‌ازای هر پروژه بالا می‌آید (نیک‌پلاس فقط gateway `Sep` را زیر namespace خودش `nikplus/online-shop/prd/payment-service` اجرا می‌کند؛ `corevia-payment`/کورویا کلاب علاوه بر آن gateway `IranTarakonesh` را هم زیر `corevia/club/prd/payment-service` اجرا می‌کند) — نه دو اپلیکیشن متفاوت.

تصمیم:
- ریپوی `corevia-payment` **تنها منبع حقیقت** برای سورس اپلیکیشن Payment و مستندات عمومی/سرویسی آن (specs، `AGENTS.md`، `README.md`، اسپک‌های کسب‌وکار و یکپارچه‌سازی IranTarakonesh) است. پروژه‌های C# محلی `PaymentService/PaymentService.*`، `Dockerfile`، `AGENTS.md`، `README.md` و `docs/specs/*` داخل `corevia-market` حذف می‌شوند — پیش‌شرط DEC-006 («فقط بعد از تایید End-to-End فاز ۷») برآورده شده، چون تست callback فاز ۷ قبلاً پاس شده.
- چیزی که DEC-014 درست فهمیده بود و همچنان پابرجاست: دیپلوی نیک‌پلاس دیتابیس، namespace مستقل Consul/Vault (`nikplus/online-shop/prd/payment-service`)، شبکه، و تنظیمات اجرایی خودش (`appsettings.json`، `.env`، `docker-compose.yml`) را حفظ می‌کند — هیچ‌کدام با namespace کورویا کلاب (`corevia/club/prd/payment-service`) مشترک نیست. فقط ایمیج کامپایل‌شده مشترک شده؛ داده، سکرت و config هر پروژه کاملاً ایزوله می‌ماند.
- جاب‌های CI مارکت (`build:payment-service`/`deploy:payment-service`) دیگر ایمیج را از سورس محلی نمی‌سازند؛ به‌جایش همان ایمیجی که `corevia-payment` منتشر می‌کند (`${IMAGE_REGISTRY}/payment:$VERSION`) را pull و به `${IMAGE_REGISTRY}/payment-service:$VERSION` retag می‌کنند (تا قرارداد deploy/health-check/نام‌گذاری کانتینر تغییر نکند)، بعد با `.env`/`appsettings.json`/`docker-compose.yml` مخصوص نیک‌پلاس دقیقاً مثل قبل دیپلوی می‌کنند. فایل route گیت‌وی `PaymentService/ocelot.payment.json` و فایل‌های config دیپلوی داخل `corevia-market` می‌مانند (این‌ها مال گیت‌وی/دیپلوی مارکت‌اند، نه سورس اپلیکیشن) — فقط سورس C#، Dockerfile، و مستندات سطح‌سرویس حذف می‌شوند.
- قابلیت اضافه‌ای که در ایمیج مشترک هست ولی برای نیک‌پلاس تنظیم نشده (مثل gateway IranTarakonesh) به‌صورت طراحی‌شده بی‌اثر است: `AddIranTarakoneshBankGateway` فقط اگر کلیدهای env/Vault خودش موجود باشند آن‌ها را می‌خواند و در نبودشان هرگز موقع استارت خطا نمی‌دهد.
- فاز ۸ («Cutover و کنار گذاشتن نسخهٔ Market»، طبق DEC-014 بازنشسته شده) و فاز ۱۱ («پاکسازی نهایی مصنوعات مهاجرت Payment از Market») هر دو با این تصمیم Superseded/جذب می‌شوند: این پاکسازی، نسخهٔ واقعی و اجراشدهٔ همان چیزیست که آن دو فاز توصیف می‌کردند، با scope محدود به سورس/مستندات (نه داده، config یا کانتینر در حال اجرای نیک‌پلاس).
- evidence: تایید صریح کاربر در گفتگو؛ کد `PaymentService.BankGateway.IranTarakonesh/DependencyInjection.cs` (`SetIfPresent` — تایید شد با خواندن مستقیم سورس).

### DEC-019 - CI ریپوی Payment فقط artifact می‌سازد؛ Market مالک deploy دستی نیک‌پلاس است

Status: Accepted

Context: ایمیج Payment کد مشترک اپلیکیشن است، اما config و secretهای runtime برای هر deploy جدا می‌مانند. کاربر خواسته deployها دستی باشند، ریپوی Payment فقط build/اعتبارسنجی انجام دهد و استقرار نیک‌پلاس در Market بماند.

تصمیم:
- `corevia-payment` فقط سرویس را اعتبارسنجی می‌کند و artifact immutable با قالب `corevia/payment:<Version>` منتشر می‌کند؛ pipeline آن ایمیج را به سرور منتقل یا runtime را deploy نمی‌کند.
- `corevia-market` نسخه ایمیج منتشرشده را برای نیک‌پلاس pin می‌کند، آن را با `build:payment-service` retag/منتقل می‌کند و فقط با job دستی `deploy:payment-service` deploy می‌کند.
- در deploy دستی Market، کانتینر Payment نیک‌پلاس حتی با ثابت ماندن نسخهٔ ایمیج دوباره ساخته می‌شود، چون تنظیمات Consul/Vault هنگام شروع برنامه خوانده می‌شوند. بنابراین اصلاح تنظیمات مرکزی بدون انتشار نسخهٔ جدید Payment اعمال می‌شود.
- deploy مارکت namespace و تنظیمات runtime نیک‌پلاس را حفظ می‌کند. این تصمیم هیچ deploy یا config مربوط به Club را تغییر نمی‌دهد.
- نسخه ایمیج Payment یعنی `1.0.56` از `PaymentService.Api.csproj` خوانده می‌شود؛ pin در `.env` مارکت همان artifact منتشرشده را مشخص می‌کند. چون Market دیگر `.csproj` محلی Payment ندارد، validator تغییرات نباید برای تغییر pin ایمیج آن را اجباری کند.
- همه jobهای deploy در Market دستی باقی می‌مانند.
- evidence: دستور صریح کاربر در این task؛ `.gitlab-ci.yml` در `corevia-payment`؛ `.gitlab-ci.yml` و `.env` runtime در `corevia-market`.

## Run / Usage
قبل از اجرای هر فاز از رودمپ، تصمیم‌های مرتبط باید از `Open` به `Accepted`, `Rejected`, `Deferred` یا `Superseded` تغییر کنند و لینک evidence در رودمپ ثبت شود.

## Validation / Verification
- هر تصمیم باید Status، گزینه‌ها (در صورت وجود) و evidence داشته باشد.
- تصمیم‌های Accepted باید فاز اجرایی یا spec متناظر در رودمپ داشته باشند.

## Troubleshooting
- اگر یک تصمیم هنوز evidence ندارد، Status آن `Open` یا `Proposed` باقی بماند و فاز مرتبط رودمپ شروع نشود.
- اگر outcome یک تصمیم روی نام‌گذاری، مدل احراز هویت Callback یا دامنهٔ عمومی اثر بگذارد، رودمپ وابسته هم باید هم‌زمان به‌روزرسانی شود.

## Change Log
- ۱۴۰۵/۰۷/۱۲: deploy دستی Payment در Market اکنون کانتینر نیک‌پلاس را دوباره می‌سازد تا اصلاحات Consul/Vault که هنگام شروع خوانده می‌شوند، حتی با ثابت ماندن نسخهٔ ایمیج اعمال شوند؛ Club خارج از محدوده است.
- 1405/06/25: افزودن DEC-016 (`PaymentService.Mcp` یک sibling کنار `PaymentService.Api` است) و DEC-017 (دسترسی MCP نیازمند scope صریح `payment.mcp.*` خودش است) بعد از پیاده‌سازی فاز ۹ (مهاجرت Kit) و فاز ۱۰ (سرور MCP، full endpoint parity) روی `feature/kit-migration-and-mcp`.
- 1405/06/25: افزودن DEC-018 — `corevia-payment` و `PaymentService` نیک‌پلاس در واقع یک سرویس‌اند (پرووایدر/تنظیمات سفارشی به‌ازای هر پروژه)، نه دو کدبیس جدا آن‌طور که DEC-014 فرض کرده بود؛ تا حدی جایگزین DEC-014 می‌شود (ایزولیشن config/namespace/داده پابرجاست)؛ سورس محلی `PaymentService` داخل `corevia-market` به نفع ایمیج منتشرشدهٔ ریپوی مستقل حذف می‌شود، و نیت فاز ۸/فاز ۱۱ را جذب می‌کند.
- 1405/06/24: افزودن DEC-015 — فاز ۴ در سطح مکانیزم CI/CD/Deploy کامل حساب شد؛ آماده‌سازی کامل اجرایی (JWT_SECRET، دیتابیس) به فاز ۵/۶ موکول شد. طبق تایید صریح کاربر بعد از اجرای واقعی فاز ۴.
- 1405/06/24: افزودن DEC-014 — `corevia-payment` اولین سرویس پروژهٔ مستقل «کورویا کلاب» است، نه جایگزین/ادامهٔ سرویس واقعی نیک‌پلاس؛ فاز ۸ (Cutover) کاملاً خارج از Scope شد؛ تمام config (نه فقط کلیدهای IranTarakonesh) زیر `corevia/club/prd/payment-service` می‌رود؛ DEC-011 نیازمند بازبینی فرض اشتراک شبکه با سرویس‌های نیک‌پلاس است.
- 1405/06/23: ایجاد backlog اولیهٔ تصمیم‌ها برای مهاجرت ریپوی Payment و پرووایدر IranTarakonesh؛ ۷ تصمیم Accepted ثبت شد.
- 1405/06/23: افزودن DEC-008 (قرارداد نام‌گذاری Vault/Consul، Accepted، مبتنی بر مسیر واقعی و زندهٔ `PaymentService`)، DEC-009 (سازگاری دامنهٔ Callback با الگوی واقعی `nikplusco.com`، **Open** — باید قبل از فاز ۶ بسته شود)، و DEC-010 (استراتژی Rollback فاز ۶/۸، Accepted).
- 1405/06/23: افزودن DEC-011 (ایزولیشن deploy روی سرور ۱۵۵ — تفکیک از سرور ۱۵۷ — با namespace/ایمیج/پورت مجزا، مبتنی بر `docker-compose.yml` و `gitlab-ci.yml` واقعی موجود، Accepted) و DEC-012 (قرارداد CI/CD/Image/Versioning مستقل corevia-payment، Accepted).
- 1405/06/24: افزودن DEC-013 (namespace مستقل Vault/Consul `corevia/club` به‌جای مسیر مشتری نیک‌پلاس؛ Accepted طبق تایید صریح کاربر) و Superseded شدن بخش مسیر DEC-008؛ دلیل: `corevia-payment` مالِ نیک‌پلاس نیست و پروژهٔ «کورویا کلاب» با پیمنت شروع شده و سرویس‌های دیگری هم بعداً به همین namespace اضافه می‌شوند.

## Ownership
Platform Engineering, Backend Engineering
