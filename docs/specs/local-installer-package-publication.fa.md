[English](./local-installer-package-publication.md)

# انتشار پکیج سرویس‌های Local Installer

## هدف

با هر تغییر نسخه canonical سرویس Market، پکیج local مستقل از مشتری منتشر و با هر تغییر example ثبت‌شده سرویس، templateهای کانفیگ installer همگام شوند.

## دامنه

pipeline پایین‌دستی Market به bootstrap-installer و هشت سرویس ثبت‌شده در registry اینستالر را پوشش می‌دهد.

## پیش‌نیازها

- مقدار واقعی `*_APP_VERSION` سرویس افزایش یافته باشد.
- هر تغییر در پیاده‌سازی یا رفتار runtime باید پیش از commit نسخه واقعی همان سرویس را افزایش دهد؛ انتشار binary تغییرکرده با نسخه immutable قبلی ممنوع است.
- پروژه bootstrap-installer به Job Token پروژه Market اجازه دسترسی بدهد.
- credentialهای Nexus متغیر protected پروژه پایین‌دستی باشند.

## پیکربندی

برای انتشار package، Market متغیرهای `MARKET_REF`، `MARKET_BASE_REF`، مقدار `COREVIA_RELEASE_KIND=market-services` و `COREVIA_SERVICE_IDS=auto` را ارسال می‌کند. برای همگام‌سازی template همان refها با `COREVIA_RELEASE_KIND=market-config-templates` ارسال می‌شوند.

job مسدودکننده قرارداد example از image نسخه‌دار داخلی
`corevia/bootstrap-installer-ci:1.0.0` اجرا می‌شود و هنگام pipeline، Ruby یا Git
را از repository عمومی Alpine نصب نمی‌کند.

## اجرا و استفاده

commit روی `wc-develop` که فایل نسخه `.env` یکی از سرویس‌های ثبت‌شده را تغییر دهد پروژه `corevia/bootstrap-installer` را trigger می‌کند. pipeline پایین‌دستی دو ref مارکت را مقایسه، فقط سرویس‌های تغییرکرده را برای همه RIDهای پشتیبانی‌شده build و archiveهای immutable را در Nexus موقت منتشر می‌کند.

commit روی `wc-develop` که `.env.example` یا `appsettings.example.json` یک سرویس ثبت‌شده را تغییر دهد، pipeline پایین‌دستی مخصوص template را اجرا می‌کند. `appsettings.example.json` قرارداد اصلی template کانفیگ Consul است و `.env.example` پس از کنار گذاشتن کلیدهای bootstrap اینستالر و کلید نسخه سرویس، قرارداد declarationهای environment/Vault است. فایل‌های واقعی `.env` و `appsettings.json` ورودی template نیستند. تغییر example باعث build یا انتشار دوباره binary سرویس نمی‌شود.

فایل‌های example قراردادهای محافظت‌شده source هستند و حذف آن‌ها ممنوع است. هر تغییر پیاده‌سازی که کلید config یا secret را اضافه، حذف، rename یا reshape کند یا رفتار/default آن را تغییر دهد، باید example مربوط را در همان merge request به‌روزرسانی کند. CI مارکت نبودن جفت example، پوشش ناقص کلیدهای source واقعی و تغییر `.env` یا `appsettings.json` بدون تغییر example متناظر را رد می‌کند.

commit صرفاً example همچنان فقط تغییر template است: هیچ‌کدام از
`.env.example` یا `appsettings.example.json` به‌تنهایی bump نسخه binary سرویس
نمی‌خواهند. در مقابل، تغییر پیاده‌سازی `DidarSyncService` (deprecated ولی هنوز
ثبت‌شده تا یک حذف بعدی) همان gate اجباری نسخه در `.env` و `.csproj` را دارد که
برای سرویس‌های ثبت‌شده دیگر اجرا می‌شود؛ بنابراین trigger انتشار package آن
بی‌صدا جا نمی‌افتد. `WooSyncService` کاملاً از مونوریپو حذف و به‌عنوان provider
ووکامرس به ریپوی `corevia-sync` منتقل شد، پس دیگر بخشی از این registry نیست.

تغییر قرارداد cross-project در `.gitlab-ci.yml` یک reconcile کامل registry اجرا می‌کند تا مسیرهای canonical اولیه یا migration بعدی CI هیچ نسخه موجودی را منتشرنشده باقی نگذارد.

profile مشتری خارج از این trigger است. مشتری فقط زمانی نسخه جدید را دریافت می‌کند که profile ثبت‌شده همان مشتری صریحاً به نسخه اشاره کند و commit شود.

## اعتبارسنجی

- ruleهای trigger همه فایل‌های نسخه registry اینستالر را پوشش می‌دهند.
- ruleهای template هر دو فایل example تمام سرویس‌های ثبت‌شده را پوشش می‌دهند.
- تشخیص سرویس تغییرکرده برای sync از مسیر exampleها و برای انتشار package از فایل نسخه استفاده می‌کند.
- افزودن، حذف و تغییر مقدارهای Consul از `appsettings.example.json` و declarationهای Vault از `.env.example` به‌علاوه secretهای اجباری profile پیروی می‌کنند.
- تمام APIهای مارکت جفت example خود را حفظ می‌کنند و تغییر config/secret در همان merge request روی آن جفت اعمال می‌شود.
- تغییر صرفاً example نه gate انتشار binary را پاس می‌کند و نه آن را فعال می‌کند.
- تغییر پیاده‌سازی DidarSync به version source واقعی همان سرویس نیاز دارد.
- validation فایل‌های example از toolchain داخلی ازپیش‌ساخته‌شده و بدون نصب package هنگام اجرا استفاده می‌کند.
- build پایین‌دستی از commit SHA دقیق Market استفاده می‌کند.
- مسیر immutable موجود باید byte یکسان داشته باشد و هر upload read-back می‌شود.

## رفع اشکال

اگر pipeline پایین‌دستی شروع نشد، تغییر فایل نسخه واقعی یا یکی از دو فایل example و رسیدن commit به `wc-develop` را بررسی کنید. خطای clone با `403` نیازمند مجوز Job Token بین پروژه‌ها یا `MARKET_REPOSITORY_URL` محافظت‌شده است.

## تغییرات

- 2026-09-22: `WooSyncService` از متن registry سرویس‌های installer حذف شد؛ این سرویس کاملاً از مونوریپو حذف و به‌عنوان provider ووکامرس به ریپوی `corevia-sync` منتقل شد. `DidarSyncService` همچنان ثبت‌شده است و الان deprecated علامت‌گذاری شده و منتظر حذف بعدی است.
- 2026-07-24: استقلال sync صرفاً example از انتشار binary حفظ و gate نسخه
  غایب WooSync/DidarSync اضافه شد.
- 2026-07-24: همگام‌سازی example-driven templateهای Consul/Vault بدون build دوباره binary سرویس اضافه شد.
- 2026-07-24: قراردادهای example مارکت محافظت و guard مسدودکننده پوشش example به CI اضافه شد.
- 2026-07-24: انتشار سرویس local مستقل از مشتری بر اساس تغییر فایل نسخه اضافه شد.

## مالکیت

Platform Engineering.
