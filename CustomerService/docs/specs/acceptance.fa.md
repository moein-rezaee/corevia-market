# معیارهای پذیرش مهاجرت Runtime برای CustomerService

[English](./acceptance.md) | [فارسی](./acceptance.fa.md)

## مشتری حقیقی موجود

- با فرض اینکه مشتری حقیقی بر اساس کد ملی، تلفن، ایمیل یا نام/نام خانوادگی دقیق از قبل وجود دارد
- وقتی `POST /v1/api/RealCustomer` فراخوانی می‌شود
- آنگاه شناسه مشتری موجود برگردانده می‌شود و شناسه جدیدی در سپیدار تخصیص داده نمی‌شود.

- با فرض نبود مشتری match‌شده
- وقتی مشتری حقیقی ایجاد می‌شود
- آنگاه `phoneNumber` ارسالی ذخیره می‌شود و تمام شناسه‌ها از `FMK.spGetNextId` گرفته می‌شوند.

- با فرض اینکه عنوان تفصیلی در `ACC.DL` از قبل وجود دارد
- وقتی مشتری حقیقی با همان نام و نام خانوادگی ایجاد می‌شود
- آنگاه `DLId` موجود استفاده می‌شود و رکورد تکراری در `ACC.DL` درج نمی‌شود.

## Scenario 1: Local Audit And Cleanup

- Given: فایل‌های runtime محلی (`appsettings.json`، `.env` واقعی، `docker-compose.yml`، `Program.cs`، option classها) inventory شده‌اند.
- When: کلیدهای بلااستفاده/duplicate و کلیدهای secret/runtime از `.env` حذف می‌شوند.
- Then: `.env` محلی فقط کلیدهای bootstrap/provider و نسخه سرویس را نگه می‌دارد و secret hardcoded باقی نمی‌ماند.

## Scenario 2: Centralized Config And Secrets

- Given: Consul prefix و Vault path مخصوص سرویس مشخص شده‌اند.
- When: کانفیگ غیرحساس در Consul و secretها در Vault با قرارداد نام‌گذاری پروژه provision می‌شوند.
- Then: runtime مقدارهای merged را از طریق `AddConfigLoaderExtension(...)` دریافت می‌کند و مصرف‌کننده‌ها از `IConfiguration` می‌خوانند.

## Scenario 3: Discovery And Bootstrap

- Given: metadata مربوط به service discovery برای `customer-service` تعریف شده است.
- When: registration و health check سرویس در Consul به‌صورت operational (خارج از app-config keyهای سرویس) provision می‌شود و pipeline مسیر `.../customer-service` را از متغیرهای shared CI مشتق می‌کند.
- Then: سرویس با `/health` به‌صورت healthy ثبت می‌شود و deploy flow با قرارداد runtime متمرکز هم‌راستا است.

## Scenario 4: Sepidar Endpoint Resolution

- Given: در Consul discovery یک registration سالم با فرمت استاندارد `nikplus-prd-online-shop-node-port` وجود دارد (برای Sepidar: `nikplus-prd-online-shop-sepidar-gateway-5090`).
- When: `SepidarClient` ساخته می‌شود.
- Then: آدرس پایه Sepidar از discovery و با کلیدهای متمرکز `ServiceDiscovery:Services:Sepidar:ServiceName` / `ServiceDiscovery:Services:Sepidar:ServiceNames` resolve می‌شود و hardcode نیست.

## Scenario 5: Fallback برای Discovery وابستگی‌ها

- Given: کلیدهای `ServiceDiscovery:Services:Sepidar` و `ServiceDiscovery:Services:Identity` پیکربندی شده‌اند و کلیدهای URL سازگار در environment موجود هستند.
- When: provider مربوط به discovery در دسترس نیست یا endpoint سالم برنمی‌گرداند.
- Then: CustomerService به fallback با `SEPIDAR_BASE_URL` و `IDENTITY_BASE_URL`/`ServiceAuth:IdentityBaseUrl` از `IConfiguration` (env لودشده) سوئیچ می‌کند.

## Scenario 5: Identity Endpoint Resolution For ServiceAuth

- Given: در Consul discovery یک registration سالم با فرمت استاندارد `nikplus-prd-online-shop-node-port` وجود دارد (برای Identity: `nikplus-prd-online-shop-identity-service-5270`).
- When: جریان token/introspection مربوط به ServiceAuth اجرا می‌شود.
- Then: endpoint مربوط به Identity از `ServiceDiscovery:Services:Identity:ServiceName` / `ServiceDiscovery:Services:Identity:ServiceNames` resolve می‌شود.

## Scenario 6: نرمال‌سازی ارقام در جستجوی شماره تلفن

- Given: شماره مشتری در داده‌های upstream وجود دارد و ورودی می‌تواند با ارقام انگلیسی، فارسی یا عربی-هندی باشد.
- When: `GET /v1/api/Customer/ByPhone/{phoneNumber}` فراخوانی می‌شود.
- Then: lookup قبل از مقایسه قالب شماره و نوع رقم را نرمال‌سازی می‌کند و برای همه این حالت‌ها همان مشتری را برمی‌گرداند.

## Scenario 7: مسیر سریع و امن جستجوی تلفن برای Checkout
- Given: checkout سبد خرید `GET /v1/api/Customer/ByPhone/{phoneNumber}` را بدون `fresh=true` صدا می‌زند و مشتری در لیست cache شده وجود دارد.
- When: hydrate کامل مشتری از SepidarGateway کند، ناموفق، یا طولانی‌تر از timeout caller است.
- Then: CustomerService مشتری cache شده را برمی‌گرداند و در مسیر پیش‌فرض `GET /v1/api/Customers/{CustomerID}` را روی SepidarGateway صدا نمی‌زند.

## Scenario 8: جستجوی تلفن با Fresh صریح
- Given: caller برای `GET /v1/api/Customer/ByPhone/{phoneNumber}` صراحتا `fresh=true` ارسال می‌کند.
- When: مشتری cache شده پیدا می‌شود و مانده‌حساب (`AccountingRemainder`) نداره.
- Then: CustomerService یه hydration هدفمند و با بودجه‌ی زمانی (فعلاً ۴ ثانیه) فقط برای همون یک مشتری تلاش می‌کنه، و اگه hydrate ناموفق شد یا از بودجه گذشت به مشتری cache‌شده fallback می‌کنه.

## Scenario 8b: جستجوی Fresh هیچ‌وقت کل لیست مشتریان رو دوباره نمی‌کشه
- Given: هر caller برای `GET /v1/api/Customer/ByPhone/{phoneNumber}` یا `GET /v1/api/Me/Customer` (که پیش‌فرضش `fresh=true` هست) `fresh=true` می‌فرسته.
- When: CustomerService به درخواست سرویس می‌ده.
- Then: نباید `SepidarDataCache.RefreshCustomersAsync()` (یه بازخوانی کامل و بدون محدودیت از کل لیست مشتریان سپیدار) رو به‌عنوان بخشی از سرویس‌دهی به اون درخواست تک‌مشتری صدا بزنه. یه رگرسیون اینجا روی production شیپ شد و هر لود صفحه پروفایل رو به یه انتظار چند دقیقه‌ای تبدیل کرد قبل از این‌که رفع بشه؛ به `changelog.md` ورودی `1.0.23` نگاه کنید.

## Scenario 9: خواندن Fresh پروفایل احرازشده
- Given: خواندن پروفایل احرازشده (`GET /v1/api/Me/Customer`، پیش‌فرض `fresh=true`) بعد از شارژ موفق کیف پول یا پرداخت آنلاین انجام می‌شود، یا صرفاً اولین لود پروفایل بعد از لاگین هست.
- When: درخواست سرویس داده می‌شه.
- Then: CustomerService نام واقعی مشتری و فیلدهای مانده‌حساب رو در محدوده‌ی بودجه‌ی hydration (چند ثانیه) برمی‌گردونه، نه یه placeholder قدیمی و نه یه انتظار چند دقیقه‌ای.

## Scenario 10: نرمال‌سازی business id تقسیمات کشوری
- Given: سپیدار داده کشور، استان یا شهر را در cache تقسیمات کشوری با شناسه عددی خام provider برمی‌گرداند.
- When: CustomerService تقسیمات کشوری را برای فلوهای آدرس پروفایل یا سبد خرید می‌خواند یا refresh می‌کند.
- Then: شناسه کشور، استان، شهر و referenceهای والد قبل از رسیدن به مصرف‌کننده‌ها به business id سرویس CustomerService normalize می‌شوند.

## Scenario 7: مجوز ایجاد مشتری حقیقی

- Given: یک توکن سرویس با scope `customer.write` وجود دارد.
- When: `POST /v1/api/RealCustomer` فراخوانی می‌شود.
- Then: درخواست با `201` موفق می‌شود و `{ id }` برمی‌گردد.

## Negative Scenarios

- نبود config الزامی:
  - bootstrap warning صریح ثبت می‌کند و fallback به local انجام می‌شود؛ تا اصلاح config متمرکز، migration تایید نهایی نمی‌گیرد.
- نبود secret الزامی:
  - bootstrap warning صریح ثبت می‌کند و fallback به local انجام می‌شود؛ تا اصلاح secret، migration تایید نهایی نمی‌گیرد.
- خطای `401/403` provider:
  - خطای دسترسی provider + فعال شدن fallback در لاگ ثبت می‌شود، بدون افشای secret.
- path/mount/prefix نامعتبر:
  - bootstrap prefix/path مشکل‌دار را log می‌کند و سرویس با fallback عملیاتی می‌ماند.
- failure در discovery registration:
  - گیت validation runtime شکست می‌خورد و migration کامل محسوب نمی‌شود.
- violation در bootstrap order:
  - هر options binding قبل از `AddConfigLoaderExtension(...)` غیرمنطبق است و باید اصلاح شود.

## Observability

- لاگ‌های الزامی از shared `Logging`:
  - warning فعال شدن fallback برای config center
  - warning فعال شدن fallback برای secret store
  - startup logها، request logها و health checkها
- مسیر خطا/شکل exception الزامی از shared `ErrorHandling`:
  - خطاهای سرویس/کسب‌وکاری از مسیر استاندارد ProblemDetails مشترک عبور می‌کنند.
- پیام‌های human-readable موردنیاز برای اپراتور:
  - پیام کوتاه و قابل اقدام برای خطای provider/prefix/path، بدون افشای secret.

## Final Review Gate

- فایل‌های local بعد از migration cleanup شده‌اند: بله.
- runtime token/credentialهای واقعی validate شده‌اند: در rollout الزامی.
- inject شدن در `IConfiguration` validate شده است: در rollout الزامی.
- حداقل یک endpoint وابسته به config/secret smoke test را پاس کرده: در rollout الزامی.
- registration discovery و health endpoint validate شده‌اند: در rollout الزامی.

<!-- CHANGE_GOVERNANCE_SPEC_2026_02_17 -->

## Change Governance Requirements

- برای هر تغییر، ارزیابی version bump الزامی است.
- اگر رفتار runtime/deployment تغییر کند، در صورت نیاز main environment version key و project version metadata باید به‌روزرسانی شوند.
- وقتی قرارداد/رفتار/validation/error handling تغییر می‌کند، spec و implementation باید هم‌زمان به‌روزرسانی شوند.
- کیفیت implementation باید این موارد را حفظ کند:
  - Clean Code
  - Clean Architecture boundaries
  - CQRS + Vertical Slice compatibility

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
