[English](./changelog.md)

# Global Spec Changelog (فارسی)

## 0.6.58 (2026-10-05)
- خواندن فقط‌خواندنی Consul برای `BaseUrl` و `TokenPath` مربوط به Payment نیک‌پلاس اضافه شد؛ اطلاعات کاربری یا query احتمالی URL پوشانده می‌شود.
- metadata نسخهٔ package ریشه برای به‌روزرسانی workflow تشخیصی به `1.0.61` افزایش یافت.

## 0.6.57 (2026-10-05)
- دریافت پاسخ تشخیصی داخل کانتینر اصلاح شد تا وضعیت SEP بدون نوشتن روی فایل‌سیستم کانتینر به‌شکل امن خوانده شود.
- metadata نسخهٔ package ریشه برای به‌روزرسانی workflow تشخیصی به `1.0.60` افزایش یافت.

## 0.6.56 (2026-10-05)
- گزارش بررسی SEP نیک‌پلاس طوری تکمیل شد که فقط وضعیت و کد خطای JSON درخواست داخل کانتینر را نشان دهد و توکن را افشا نکند.
- metadata نسخهٔ package ریشه برای به‌روزرسانی workflow تشخیصی به `1.0.59` افزایش یافت.

## 0.6.55 (2026-10-05)
- بررسی با curl داخل کانتینر اضافه شد و image موقت جایگزین از Docker Hub دریافت می‌شود، چون میزبان production به Nexus خصوصی دسترسی نداشت.
- metadata نسخهٔ package ریشه برای به‌روزرسانی workflow تشخیصی به `1.0.58` افزایش یافت.

## 0.6.54 (2026-10-05)
- بررسی اتصال SEP نیک‌پلاس ابتدا از `nsenter` برای ورود به فضای شبکهٔ Payment استفاده می‌کند و فقط در صورت نیاز به کانتینر داکر موقت برمی‌گردد.
- metadata نسخهٔ package ریشه برای به‌روزرسانی workflow تشخیصی به `1.0.57` افزایش یافت.

## 0.6.53 (2026-10-05)
- بررسی دستی و مختص نیک‌پلاس SEP گسترش یافت تا درخواست مستقیم میزبان با درخواست تکه‌ای HTTP/1.1 از فضای شبکهٔ کانتینر Payment مقایسه شود؛ محتوای پاسخ دور ریخته می‌شود.
- metadata نسخهٔ package ریشه برای به‌روزرسانی workflow تشخیصی به `1.0.56` افزایش یافت.

## 0.6.52 (2026-10-04)
- یک بررسی دستی و مختص نیک‌پلاس برای SEP اضافه شد که فضای دیسک سرور، مسیر خروجی و پاسخ توکن آزمایشی را گزارش می‌کند؛ secret یا خود توکن را نمایش نمی‌دهد و توکن را باز نمی‌کند. Payment/Basket را restart نمی‌کند و پرداختی را تأیید نمی‌کند.
- metadata نسخهٔ package ریشه برای workflow تشخیصی CI به `1.0.55` افزایش یافت.

## 0.6.51 (2026-10-04)
- job فقط‌خواندنیِ لاگ پرداخت نیک‌پلاس حتی با شکست build نامرتبط قابل اجرا شد و بررسی مستندات حالا branch هدفِ قدیمی را به‌درستی به‌روزرسانی می‌کند.
- metadata نسخهٔ package ریشه برای اصلاح اعتبارسنجی CI به `1.0.54` افزایش یافت.

## 0.6.50 (2026-10-04)
- checkout بین‌پروژه‌ای Kit که CI مارکت اجازهٔ خواندنش را نداشت حذف شد. حالا همان سورس `Corevia.Kit.DatabaseConnection` از commit `43bb6b13063d69efa1305a8d6250e64540dd07f0` در مارکت نگه‌داری می‌شود و مرجع آن در `corevia-kit/UPSTREAM.yml` ثبت شده است؛ در نتیجه restore، اعتبارسنجی و build ایمیج Identity به بازتر کردن دسترسی job token نیاز ندارند. jobهای deploy همچنان دستی هستند.
- metadata نسخهٔ package ریشه برای اصلاح منبع وابستگی CI به `1.0.53` افزایش یافت.

## 0.6.49 (2026-10-04)
- یک job دستی و فقط‌خواندنی به CI مارکت اضافه شد تا خطاهای شروع پرداخت را از لاگ کانتینرهای Payment و Basket نیک‌پلاس جمع کند و اطلاعات رایجِ احراز هویت و شناسه‌های مشتری را بپوشاند. سرویس‌ها را restart نمی‌کند و برای Club اجرا نمی‌شود.
- دریافت نسخهٔ مشخص Corevia Kit برای build/test وابستگی Identity اضافه شد تا CI به checkout اعلام‌نشدهٔ کنار مخزن وابسته نباشد. (در 0.6.50 و پس از رد دسترسی job token بین پروژه‌ها، با کپی نسخه‌بندی‌شدهٔ سورس جایگزین شد.)
- metadata نسخهٔ package ریشه هم‌زمان با تغییر CI به `1.0.52` افزایش یافت.

## 0.6.48 (2026-10-04)
- deploy دستی Market اکنون در صورت استفادهٔ دوباره از همان ایمیج pinشده، کانتینر Payment نیک‌پلاس را از نو می‌سازد تا تنظیمات Consul/Vault هنگام شروع دوباره خوانده شوند. build سرویس در `corevia-payment` می‌ماند؛ deploy در Market دستی است و Club خارج از محدوده است.
- `main` با شش فایل مستندات/عملیات موجود در `develop` هم‌راستا شد و metadata ریشه به `1.0.51` افزایش یافت.

## 0.6.47 (2026-10-03)
- pin ایمیج Payment نیک‌پلاس به `1.0.56` تغییر کرد که توسط `corevia-payment` منتشر می‌شود؛ ریپوی سورس پرداخت حالا فقط اعتبارسنجی/build/publish انجام می‌دهد و انتقال ایمیج و deploy دستی در Market می‌ماند.
- الزام قدیمی change-policy برای `.csproj` محلی Payment در Market حذف شد، چون سورس/نسخه اپلیکیشن متعلق به `corevia-payment` است؛ metadata ریشه به `1.0.50` افزایش یافت.

## 0.6.46 (2026-09-22)
- `WooSyncService` کاملاً از این مونوریپو حذف شد: پوشه سورس حذف شد (`git rm -r WooSyncService`)، بلاک include مربوط به آن در `docker-compose.yml`، کلاینت M2M با نام `woosync-service` و اسکوپ‌های `woosync.read`/`woosync.write` از appsettings/seed data و اسناد `IdentityService` (`contracts.md`، `acceptance.md`)، ورودی مرده‌ی `woosync-service` از لیست gate نسخه در `scripts/docs/enforce-change-policy.sh`، ردیف `woosync-service` از `scripts/docker-build/README.md`/`.fa.md`، و defaultهای کهنه‌ی exchange با نام `woosync.events` در appsettings نمونه‌ی `InvoiceService`/`CatalogService` (به قرارداد مشترک `onlineshop.events` نرمال شد) حذف شدند. `README.md`/`.fa.md` ریشه، `shared/EventBus/README.md`، `docs/VAULT_CLEANUP_AUDIT.md`/`.fa.md` (لینک‌های مرده طبق همون الگوی RubikaBotService اصلاح شد)، و `docs/specs/acceptance.md`/`.fa.md`/`local-installer-package-publication.md`/`.fa.md` هم برای حذف ارجاعات کهنه‌ی WooSyncService به‌روزرسانی شدند. `WooSyncService` به‌عنوان provider ووکامرس به ریپوی `corevia-sync` منتقل شد؛ جایگزینی توی این مونوریپو برنامه‌ریزی نشده. `DidarSyncService` کاملاً دست‌نخورده باقی موند ولی الان صراحتاً deprecated علامت‌گذاری شده (جایگزین آن provider دیدار در `corevia-sync` است) با بنر در `README.md`/`.fa.md`، `AGENTS.md` و `docs/specs/README.md`/`.fa.md`؛ در یک پاک‌سازی جداگانه‌ی بعدی از این مونوریپو حذف خواهد شد.

## 0.6.45 (2026-09-21)
- `RubikaBotService` و `shared/RubikaBot` کاملاً حذف شدند (فاز B1 [رودمپ مادر جداسازی Market](../roadmaps/services/market-decomposition-master-roadmap.fa.md)): پوشه‌های سورس، jobهای build/deploy در `.gitlab-ci.yml` و case مربوط به health-check، ورودی‌های project/configuration در `Corevia.sln`، کامنت مرده‌ی include در `docker-compose.yml`، کلاینت M2M مربوط به `rubikabot-service` و اسکوپ `rubikabot.send` از appsettings/seed data سرویس `IdentityService`، ورودی `rubikabot-service` از `.corevia/runtime-providers.yaml` و manifest validator آن، خط مرده‌ی `COPY shared/RubikaBot/...` از Dockerfileهای `WooSyncService`/`DidarSyncService`، و اسکریپت smoke test منسوخ‌شده‌ی `scripts/catalog-cdc-test-insert/` (که مخصوص تست جریان Catalog→RubikaBot بود) حذف شدند. `overview.md`/`acceptance.md`/`README.md` ریشه (هر دو زبان) هم برای حذف ارجاعات کهنه‌ی RubikaBotService به‌روزرسانی شدند. هیچ سرویس جایگزینی توی این مونوریپو برنامه‌ریزی نشده.
- `backups/SECRET_INVENTORY_README.md` از HEAD حذف شد: این فایل حدود ۶۰ secret واقعی و plaintext از runtime (رمزهای Postgres/Redis/RabbitMQ/SQL Server، `JWT_SECRET` سراسری، M2M client secret هر سرویس، توکن‌های Consul/Vault، credential پذیرنده‌ی Sep، کلیدهای API ووکامرس، کلیدهای VAPID، توکن بات روبیکا) داشت که از ۲۰۲۶-۰۵-۰۲ commit شده بود. هر credential که توش لیست شده باید compromised در نظر گرفته و rotate بشه؛ این تغییر فقط از HEAD حذفش می‌کنه، نه از تاریخچه‌ی git.

## 0.6.44 (2026-09-19)
- Nexus مشتری‌محور مرده (`198.51.100.155`، سابقاً `srv-nikplus-155`، عدم دسترسی روی پورت‌های ۸۰۸۱/۸۰۸۲/۸۰۸۳/۸۰۸۴ تأیید شد) از defaultهای فعال سورس حذف شد: defaultهای `docker-compose.yml` و build-arg مربوط به `Dockerfile` در `WooSyncService`/`DidarSyncService`، `scripts/docker-build/README.md`، `scripts/docker-deploy/README.md`، `scripts/nexus-image-retention/README.md`/`.fa.md` و `README.md` ریشه، الان به‌صورت پیش‌فرض `nexus.example.invalid:8083` (داکر) / `:8081` (NuGet، raw) هستن. `docs/specs/contracts.md`/`.fa.md` و `docs/specs/acceptance.md`/`.fa.md` هم به‌روزرسانی شدن چون هنوز آدرس مرده رو به‌عنوان default canonical اعلام می‌کردن.
- چند بخش/جدول duplicate کهنه که از ویرایش‌های ناقص قبلی باقی مونده بودن حذف شدن (بخش «Image publishing» و مثال خراب `daemon.json` توی `README.md` ریشه؛ جدول Environment Variables توی `scripts/docker-build/README.md`؛ جدول‌های Options/Environment Variables و یه بلاک مثال خروجی توی `scripts/docker-deploy/README.md`) که defaultهای قدیمی و مرده دقیقاً بالای نسخه‌ی از قبل اصلاح‌شده نشسته بودن.
- خط «پیش‌فرض‌های CI ریشه و build محلی» توی `docs/specs/contracts.md`/`.fa.md` اصلاح شد که هم هاست هم اسم repository (`nuget-hosted`) اشتباه رو نگه داشته بود — مقدار واقعی فعلی `NUGET_SOURCE` ریشه‌ی `.gitlab-ci.yml` طبق فیکس hairpin-NAT بخش 0.6.43 برابر `http://192.0.2.2:8081/repository/nuget-group/index.json` است. defaultهای build-arg مربوط به `NUGET_SOURCE` خودِ `WooSyncService`/`DidarSyncService` مسیر جدا و متاثرنشده‌ای هستن (اونا از طریق `scripts/docker-build/build.sh` با آرگومان صریح `--network host` build می‌شن، نه همون job مدیریت‌شده با `image:` که 0.6.43 فیکسش کرد)؛ اشاره‌ی default fallback اونا به `nexus.example.invalid:8081` هنوز قطعاً نسبت به `198.51.100.155` مرده یه بهبوده، ولی روی pipeline واقعی برای همین علامت hairpin هم‌هاست تست نشده و باید دیده‌بانی بشه.
- رفرنس‌های Consul/Vault به `198.51.100.155` (پورت‌های ۸۵۰۰/۸۲۰۰) و `DEPLOY_SERVER=198.51.100.155` دست‌نخورده موندن — اون سرور برای اون مقاصد هنوز زنده‌ست؛ فقط سرویس Nexus مرده‌ش scope این تغییر بود. رکوردهای تاریخی/تاریخ‌دار (خودِ `docs/specs/changelog.md`، `docs/BASKET_1.0.11_DEPLOYMENT.md`، ورودی‌های roadmap با برچسب «Historical»/«superseded»، evidence نگه‌داشته‌شده‌ی صریح توی `docs/specs/market-payment-profile-delivery-readiness.md`/`.fa.md`) دست‌نخورده باقی موندن.
- `validate:change-policy` برای هر تغییر implementation در `WooSyncService`/`DidarSyncService` (شامل `Dockerfile`/`docker-compose.yml`) یه version-source bump می‌خواد. `WOOSYNC_APP_VERSION` توی `WooSyncService.Api/.env` به `1.5.52` و `Version` توی `.csproj` به `1.5.57`، و `DIDARSYNC_APP_VERSION`/`Version` توی `DidarSyncService.Api/.env`/`.csproj` به `0.1.29` افزایش یافت.

## 0.6.43 (2026-09-18)
- یه خطای ۴۰۱ NuGet (`NU1301`) پایدار و متناوب روی restore پکیج‌های زنده/غیرکش‌شده در CI رفع شد، که با ابزار تشخیصی read-only مربوط به source-bridge (`host-ssh.preflight`) روی `platform-01` root-cause شد: کانتینر Nexus واقعاً روی همون سروری اجرا میشه که تنها runner فعال با تگ `docker` (`corevia-platform-01-docker`، `192.0.2.2`) روشه، ولی `NUGET_SOURCE` توی `.gitlab-ci.yml` از hostname عمومی (`nexus.example.invalid`) استفاده می‌کرد که به bastion وی‌پی‌ان (`192.0.2.1`) resolve میشه — یعنی هر restore مجبور بود یه رفت‌وبرگشت اضافه (hairpin NAT) به همون ماشین خودش انجام بده. پکیج‌های کش‌شده هیچ‌وقت این مشکل رو نشون نمی‌دادن (نیازی به رفت‌وبرگشت زنده نداشتن)؛ یه پکیج واقعاً کش‌نشده همیشه این مشکل رو نشون می‌داد. `NUGET_SOURCE` به `http://192.0.2.2:8081/...` تغییر کرد — آی‌پی خصوصی خود سرور پلتفرم، نه `localhost` که تلاش اول ازش استفاده کرد و باعث شکست `validate:identity-mcp-runtime` شد (یه job مدیریت‌شده با `image:` که namespace شبکه ایزوله خودش رو داره، برخلاف job های build سرویس که با `docker build --network host` اجرا میشن و توشون `localhost` درست کار می‌کرد). `192.0.2.2` از هر دو مدل اجرا قابل‌دسترسیه.
- از طریق لیست runner ها (`GET /runners`) تایید شد که تنها runner دیگه با تگ `docker` غیرفعال/stale هست، پس این تغییر ریسک اشتباه‌مسیریابی build روی یه سرور دیگه رو نداره.
- metadata نسخه package ریشه به `1.0.49` افزایش یافت.

## 0.6.42 (2026-09-17)
- سورس اپلیکیشن محلی `PaymentService` به نفع ریپوی مستقل `corevia-payment` کنار گذاشته شد (DEC-018): `build:payment-service` الان به‌جای build از سورس محلی، ایمیجی که CI خودِ `corevia-payment` منتشر می‌کند را pull و retag می‌کند.
- `PAYMENT_APP_VERSION` توی `PaymentService/PaymentService.Api/.env` الان اسم تگ ایمیج `corevia-payment` برای pull کردن است، نه یک نسخهٔ build-شدهٔ محلی؛ روی `1.0.14` تنظیم شد که تگی واقعاً منتشرشده توسط `corevia-payment` است.
- metadata نسخه package ریشه به `1.0.48` افزایش یافت.

## 0.6.41 (2026-07-24)
- همگام‌سازی template اینستالر مستقل از انتشار artifact سرویس باقی ماند؛ تغییرهای `.env.example` و `appsettings.example.json` دیگر تغییر پیاده‌سازی binary سرویس محسوب نمی‌شوند.
- gateهای غایب WooSyncService و DidarSyncService اضافه شدند تا تغییر پیاده‌سازی هر کدام هم نسخه واقعی سرویس در `.env` و هم نسخه `.csproj` را به‌روزرسانی کند.
- validator مسدودکننده example از `ruby:3.3-alpine` عمومی و `apk add` هنگام اجرا به image داخلی ازپیش‌ساخته‌شده Corevia منتقل شد.
- metadata نسخه package ریشه برای اصلاح policy انتشار در سطح ریپو به `1.0.7` افزایش یافت.

## 0.6.29 (2026-09-03)
- ruleهای build و deploy سرویس‌های Identity و OTP طوری اصلاح شد که با تغییر تنظیمات CI هم اجرا شوند؛ در نتیجه اصلاحات ادغام‌شده‌ی OTP واقعاً روی سرور ۱۵۵ تحویل می‌شوند و فقط در سورس باقی نمی‌مانند.
- metadata نسخه package ریشه به `1.0.46` افزایش یافت.

## 0.6.28 (2026-09-03)
- مسیر SSH تحویل بک‌اند در CI به آدرس قابل‌دسترسی NetBird برای سرور ۱۵۵ یعنی `192.0.2.7` منتقل شد؛ آدرس عمومی از runner timeout می‌شد.
- endpointهای عمومی سرویس‌ها بدون تغییر ماندند و این اصلاح فقط مسیر runner تا میزبان deploy را درست می‌کند.
- metadata نسخه package ریشه به `1.0.45` افزایش یافت.

## 0.6.27 (2026-09-03)
- CI بک‌اند اصلاح شد تا هر image ساخته‌شده مستقیم روی میزبان deploy stream شود و archive حجیم به artifactهای گیت‌لب آپلود نشود.
- registry اصلی Nexus برای build و publish حفظ شد و در عین حال وابستگی به اتصال ناپایدار Docker Nexus از سمت سرور production حذف شد.
- metadata نسخه package ریشه به `1.0.44` افزایش یافت.

## 0.6.26 (2026-09-03)
- jobهای deploy بک‌اند تغییر کردند تا image دقیق ساخته‌شده در job متناظر build را به‌صورت artifact موقت منتقل کنند و قبل از اجرای Compose روی سرور ۱۵۵ load کنند.
- وابستگی deploy production به دسترسی سرور به endpoint داکر Nexus حذف شد؛ build و publish همچنان از `nexus.example.invalid:8083` و NuGet از `nexus.example.invalid:8081` استفاده می‌کنند.
- metadata نسخه package ریشه به `1.0.43` افزایش یافت.

## 0.6.25 (2026-08-28)
- imageهای job و service در CI، defaultهای build/publish/deploy داکر، fallbackهای Compose/Dockerfile و sourceهای NuGet مارکت با مسیرهای canonical Nexus هم‌راستا شدند: داکر `nexus.example.invalid:8083` و NuGet روی `nexus.example.invalid:8081`.
- referenceهای فعال مسیرهای بازنشسته `192.0.2.2:8082`، `198.51.100.155:8082` و `18882` از مسیر تحویل مارکت حذف شدند.
- credentialهای ذخیره‌شده در سورس حذف و ورودی runtime به همراه secret موقت Docker BuildKit برای restore NuGet جایگزین شد.
- metadata ریشه به `1.0.38` افزایش یافت و version sourceهای متناظر `.env`/`.csproj` سرویس‌ها طبق governance repository افزایش یافتند.

## 0.6.24 (2026-08-05)
- لاگ JSON داکر همه کانتینرهای بک‌اند به پنج فایل ۲۰ مگابایتی محدود شد.
- categoryهای پرحجم framework، Entity Framework، HTTP client و Ocelot در Production به سطح Warning محدود شدند و Informationهای برنامه حفظ شدند.
- curl بازسازی‌شده downstream سپیدار به سطح Debug منتقل شد و masking مربوط به Authorization همچنان الزامی است.
- metadata ریشه به `1.0.37` و نسخه runtime همه سرویس‌های بک‌اند افزایش یافت تا deploy همه کانتینرهای متاثر را با policy جدید recreate کند.

## 0.6.23 (2026-07-28)
- سیاست ممیزی مستندات اصلاح شد تا artifactهای عملیاتی backup و لینک‌های placeholder بین‌ریپوییِ قابل resolve نبودن، intentional در نظر گرفته شوند.
- تنظیم موقت حداقل موجودی نمایش CatalogService و فیلتر storefront مبتنی بر Consul ثبت شد.

## 0.6.22 (2026-07-27)
- jobهای build داکر بک‌اند به استفاده از host network تغییر کردند تا restore پکیج‌های NuGet از داخل build container به endpoint خصوصی Nexus دسترسی داشته باشد.
- metadata نسخه package ریشه به `1.0.36` افزایش یافت.

## 0.6.21 (2026-07-22)
- تمام referenceهای image مربوط به job و service در GitLab CI به endpoint خصوصی و قابل‌دسترسی Nexus یعنی `192.0.2.2:8082` اصلاح شدند؛ hostname قبلی `nexus.example.invalid` قبل از شروع jobها روی runner پلتفرم timeout می‌شد.
- metadata نسخه package ریشه به `1.0.35` افزایش یافت.

## 0.6.19 (2026-07-11)
- persistence و sync پویای Consul برای subscriptionهای Push در CI/CD NotificationService اضافه شد.
- metadata نسخه package ریشه به `1.0.33` افزایش یافت.

## 0.6.20 (2026-07-11)
- دپلوی host دیگر به alias داخلی Consul وابسته نیست و provisioning کلید مرکزی به workflow runtime-provider سپرده شد.
- metadata نسخه package ریشه به `1.0.34` افزایش یافت.

## 0.6.18 (2026-07-10)
- reconciliation لیست پیش‌فاکتورهای نمایه در OrderService برای خواندن‌های فیلترشده اصلاح شد. local async orderهای checkout قبل از اعمال فیلتر باز/بسته با Quotation provider خود همگام می‌شوند؛ اگر remote list فیلترشده Quotation بسته‌شده را حذف کرده باشد، OrderService همان provider order را مستقیم می‌خواند.
- metadata نسخه runtime سرویس OrderService به `1.2.23` افزایش یافت.

## 0.6.17 (2026-07-10)
- بستن پیش‌فاکتور checkout در PaymentService تغییر کرد تا بعد از ثبت فاکتور مستقیم، اول order محلی اولیه در OrderService بسته شود؛ با این کار همان projection کش‌شده‌ای که لیست پیش‌فاکتورهای پروفایل از آن استفاده می‌کند بلافاصله `Closed=true` می‌شود. اگر بستن local order ممکن نبود، PaymentService همچنان با business id پیش‌فاکتور سپیدار resolve‌شده fallback می‌کند.
- metadata نسخه runtime سرویس PaymentService به `1.0.50` افزایش یافت.

## 0.6.16 (2026-07-09)
- نتیجه موفق بستن یا بازکردن پیش‌فاکتور سپیدار اکنون در cache محلی و cache لیست OrderService همگام می‌شود تا وضعیت پیش‌فاکتور پس از پرداخت بلافاصله در نمایه کاربر دیده شود.
- خواندن fresh لیست OrderService اکنون projectionهای local قدیمی را با وضعیت بسته‌شدن تازه سپیدار reconcile می‌کند.
- نتیجه commandهای فاکتور و رسید مبتنی بر فاکتور به‌صورت write-through در cache اعمال می‌شود تا refresh کامل و کند لیست Sepidar وارد مسیر پرداخت نشود.
- metadata نسخه runtime سرویس OrderService به `1.2.22` افزایش یافت.
- metadata نسخه runtime سرویس InvoiceService به `1.0.61` افزایش یافت.

## 0.6.15 (2026-07-08)
- قالب مانده حساب در SMS فاکتور checkout اصلاح شد تا وضعیت بدهکار/بستانکار قبل از مبلغ بیاید و واحد ریال انتهای template فراپیامک درست بماند.
- بستن پیش‌فاکتور در PaymentService برای خرید آنلاین از business id پیش‌فاکتور سپیدار resolve‌شده استفاده می‌کند، نه الزاماً order id اولیه پرداخت؛ بنابراین بعد از ثبت فاکتور مستقیم، همان پیش‌فاکتور واقعی بسته می‌شود.

## 0.6.14 (2026-07-08)
- برای retry پس‌پردازش PaymentService backoff اضافه شد تا رکوردهای پرداخت قدیمی شکست‌خورده دیگر هر ۱۵ ثانیه به OrderService درخواست نزنند، در حالی که پرداخت‌های آنلاین جدید همچنان بلافاصله پردازش می‌شوند.

## 0.6.13 (2026-07-08)
- ruleهای اختصاصی PaymentService در GitLab اصلاح شد تا تغییرهای workflow ریشه `.gitlab-ci.yml` واقعاً `build:payment-service` را trigger کنند و gate دستی `deploy:payment-service` را نشان دهند. با این اصلاح، fixهای CI سرویس Payment می‌توانند image bump شده `payment-service:1.0.46` را rebuild و deploy کنند.

## 0.6.12 (2026-07-07)
- اگر بعد از ثبت موفق receipt و فاکتور مستقیم، مرحله نهایی بستن Quotation/پیش‌فاکتور در OrderService/Sepidar شکست بخورد، پرداخت خرید آنلاین همچنان قابل retry می‌ماند. PaymentService اکنون marker بستن پیش‌فاکتور را idempotent retry می‌کند و receipt، invoice یا SMS فاکتور تکراری نمی‌سازد.
- تأخیر retry پس‌پردازش PaymentService کاهش یافت تا پرداخت‌های آنلاین جدید ظرف چند ثانیه پردازش شوند و پشت interval قبلی پنج‌دقیقه‌ای یا رکوردهای retry قدیمی معطل نمانند.
- قبل از ساخت Docker image سرویس Payment یک مرحله cleanup اضافه شد تا پرشدن cache/layerهای Docker runner باعث شکست `dotnet restore` با خطای `No space left on device` نشود.
- تغییرهای ریشه `.gitlab-ci.yml` به ruleهای build/deploy سرویس Payment اضافه شد تا fixهای CI مربوط به workflow ساخت Payment واقعاً job تازه Payment را روی `develop` ظاهر کنند.

## 0.6.40 (2026-06-25)
- fallbackهای دستی و بدون شرط تغییر از build jobهای بک‌اند حذف شد تا pipelineهای fix بعدی stageهای build نامرتبط نسازند. build/deploy سرویس‌ها از این به بعد با تغییر service-scoped، تغییر shared code، یا تغییر صریح قرارداد runtime-provider فعال می‌شوند.

## 0.6.39 (2026-06-25)
- fan-out سراسری `.gitlab-ci.yml` از ruleهای `changes` مربوط به build/deploy سرویس‌ها حذف شد. تغییرات manifest/script مربوط به runtime-provider همچنان همه ۱۲ سرویس را فعال می‌کند، اما fixهای CI که فقط به یک سرویس مربوط‌اند از این به بعد با marker/spec داخل همان سرویس فقط همان سرویس را trigger می‌کنند.

## 0.6.38 (2026-06-25)
- deploy روبیکابات با همان flow بوت‌استرپ provider سایر سرویس‌های Market هم‌راستا شد. اکنون tokenهای runtime کانسل/والت را داخل `.env`های سینک‌شده سرویس inject می‌کند و دیگر روی fallback قدیمی `JWT_SECRET` محلی یا `.env.bak` متوقف نمی‌شود؛ سکرت‌های runtime از مسیر ConfigLoader/Vault خوانده می‌شوند.

## 0.6.37 (2026-06-25)
- jobهای deploy بک‌اند اصلاح شدند تا `VAULT_MOUNT`، `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH` را قبل از checkهای runtime provider از `.env` سینک‌شده همان سرویس روی سرور بخوانند. متغیرهای CI فقط fallback هستند؛ بنابراین gateهای دستی deploy وقتی bootstrap provider طبق قرارداد per-service در source نگهداری می‌شود و در GitLab به‌صورت global تعریف نشده، روی `VAULT_MOUNT is required` fail نمی‌شوند.

## 0.6.36 (2026-06-25)
- فایل‌های قرارداد runtime-provider به همه ruleهای `changes` مربوط به build/deploy backend اضافه شد تا تغییر validator، manifest یا wrapperهای CI برای هر ۱۲ سرویس Market استیج build و gateهای deploy دستی را فعال کند.

## 0.6.35 (2026-06-25)
- اعتبارسنجی runtime-provider اصلاح شد تا pipelineهای merge request بدون نیاز به credentialهای محافظت‌شده runtime، static contract را چک کنند و branchهایی که credential دارند همچنان بتوانند readback زنده Consul/Vault را اجرا کنند.

## 0.6.34 (2026-06-25)
- قرارداد runtime provider برای حالت split شدن repoها استاندارد شد: Consul از `CONFIG_CENTER_PREFIX=<company>/<project>/<env>/<service>` کامل استفاده می‌کند و Vault از `VAULT_MOUNT=<company>/<project>` به‌همراه `SECRET_STORE_PATH=<env>/<service>` relative استفاده می‌کند.
- اعتبارسنجی per-service قبل از build/deploy اضافه شد؛ شامل readback واقعی Consul/Vault و رد کردن drift مربوط به `secret-store/vault/mount` در app-config داخل Consul.
- قرارداد قبلی mount در appsettings/Consul حذف و Vault bootstrap به environment منتقل شد.

[English](./changelog.md) | [فارسی](./changelog.fa.md)

## 0.6.17 (2026-05-25)
- پیش‌فرض‌های pull داکر backend از دامنه بازنشسته Nexus به connector مستقیم گروه Docker در Nexus با آدرس `198.51.100.155:8084` منتقل شد.
- پیش‌فرض‌های restore پکیج‌های NuGet از دامنه بازنشسته Nexus و مسیر کند proxy در `nuget-group` به cache hosted با آدرس `http://198.51.100.155:8081/repository/nuget-hosted/index.json` منتقل شد.
- پیش‌فرض‌های push و اسکریپت‌های Docker از registry قدیمی به connector hosted نکسوس با آدرس `198.51.100.155:8082` منتقل شد.
- Dockerfileها استاندارد شدند تا هنگام override کردن source HTTP نکسوس در build داکر، گزینه `--allow-insecure-connections` حفظ شود.
- لایه‌های restore در Dockerfileهای backend استاندارد شدند تا قبل از `dotnet restore` فقط metadataهای solution/global و فایل‌های project کپی شوند و cache مربوط به NuGet در تغییرات معمول source حفظ شود.
- Dockerfileهای backend و build argهای compose باقی‌مانده روی `DOCKER_REGISTRY=198.51.100.155:8084` برای pull کردن base imageها از Nexus هم‌راستا شدند.
- RubikaBotService و WooSyncService به لیست سرویس‌های ابزار build داکر repository اضافه شدند تا bulk build همه imageهای سرویس‌های backend را پوشش دهد.
- فایل `global.json` اضافه شد تا buildهای عادی روی SDK نصب‌شده .NET 9 ثابت بمانند و restore با SDK 10 دنبال runtime packهای net9 در Nexus نگردد.
- metadata نسخه پروژه ریشه برای تغییر رجیستری سطح repository در build/deployment به `1.0.6` bump شد.

## 0.6.16 (2026-05-22)
- پیش‌فرض‌های Nexus registry در Dockerfileهای backend، composeها و `docs-site` اصلاح شد تا referenceهای Docker بدون scheme برای مسیر Docker نکسوسِ فعال در آن زمان ساخته شوند.
- restore در CI ریشه دوباره روی Nexus NuGet group endpoint استاندارد شد و Dockerfileهای backend قبل از restore مقدار build argument مربوط به `NUGET_SOURCE` را روی `NuGet.config` اعمال می‌کنند.
- metadata نسخه پروژه ریشه برای تغییر سطح repository در build/deployment به `1.0.5` bump شد.

## 0.6.15 (2026-05-03)
- همه targetهای SSH/SCP در jobهای `deploy:*` ریشه داخل `.gitlab-ci.yml` به `DEPLOY_SSH_USER` (پیش‌فرض `leader`) منتقل شدند تا override شدن متغیرهای CI باعث انتخاب کاربر اشتباه SSH و شکست preflight احراز هویت در deploy نشود.
- برای `deploy:order-service` و `deploy:basket-service` یک preflight مبتنی بر Vault اضافه شد که قبل از restart بررسی می‌کند `JWT_SECRET` در مسیر secrets هر سرویس وجود دارد و قابل‌خواندن است؛ در نتیجه به‌جای بالا آمدن کانتینر unhealthy، deploy با خطای صریح مسیر secret fail-fast می‌شود.
- false-negative در preflight Vault روی host دیپلوی برطرف شد: وقتی `VAULT_ADDR=http://vault:8200` خارج از DNS کانتینری resolve نشود، preflight به‌صورت fallback از `http://127.0.0.1:8200` استفاده می‌کند.
- منبع توکن Vault در preflight دیپلوی order/basket استاندارد شد: ابتدا `ONLINE_SHOP_VAULT_TOKEN` و در صورت نبود آن fallback به `VAULT_TOKEN`، تا تداخل با `VAULT_TOKEN`های قدیمی سطح group رخ ندهد.
- رفتار startup در `MessagingExtension` اصلاح شد تا نبود `RABBITMQ_HOST` باعث fail شدن سرویس نشود؛ در این حالت سرویس بدون RabbitMQ بالا می‌آید و EventBus می‌تواند fallback حافظه‌ای (in-memory) را استفاده کند.

## 0.6.14 (2026-05-03)
- همه jobهای ریشه‌ی `deploy:*` در `.gitlab-ci.yml` سخت‌گیرانه‌تر شدند تا اگر لاگین رجیستری Nexus بعد از سه تلاش موفق نشد، job همان‌جا fail شود و با خطای مبهم در مرحله‌ی `docker compose pull` ادامه ندهد.
- لاگ retry برای هر تلاش حفظ شد و پیام خطای نهایی صریح (`Nexus registry login failed after 3 attempts`) اضافه شد تا علت شکست stage-deploy مستقیماً به مشکل auth/connectivity رجیستری قابل نسبت‌دادن باشد.
- مقادیر پیش‌فرض رجیستری در `docker-compose.yml` و `Dockerfile` سرویس‌های backend از هاست بازنشسته `198.51.100.155` به هاست زنده `198.51.100.155` هم‌راستا شد تا مسیرهای fallback در runtime/build دیگر به‌صورت ضمنی به Nexus قدیمی اشاره نکنند.

## 0.6.13 (2026-04-30)
- بوت‌استرپ SSH برای deploy سرویس‌های backend در `.gitlab-ci.yml` سخت‌گیرانه‌تر شد تا `SSH_PRIVATE_KEY` هم در حالت GitLab file variable (ورودی path) و هم در حالت masked/plain variable (مقدار خام کلید) به‌صورت صحیح بارگذاری شود و کلید نامعتبر تولید نکند.
- قبل از اولین `scp` در jobهای deploy ریشه، preflight اجباری احراز هویت SSH با `BatchMode` اضافه شد تا ناسازگاری کلید/کاربر سریع و شفاف در همان مرحله auth fail شود و خطا تا مرحله sync فایل‌ها به تعویق نیفتد.
- مقدار پیش‌فرض `DEPLOY_USER=leader` در CI ریشه اضافه شد تا jobهای deploy SSH با کاربر واقعی سرور هم‌راستا شوند و در نبود متغیر سطح project/group به‌صورت ضمنی روی `ubuntu` نروند.

## 0.6.12 (2026-04-29)
- jobهای ریشه‌ی `deploy:order-service` و `deploy:invoice-service` مقاوم شدند تا قبل از `docker compose pull` مقدار زنده‌ی `REGISTRY` را داخل `.env`های مقصد روی سرور بنویسند و compose دیگر در rerunهای manual به fallback رجیستری بازنشسته برنگردد.

## 0.6.11 (2026-04-29)
- همه imageهای deploy در GitLab CI ریشه، تنظیم `--insecure-registry` برای Docker-in-Docker، و URLهای environment تولید از هاست بازنشسته `198.51.100.155` به endpoint زنده `198.51.100.155` هم‌راستا شدند تا pipelineهای مستقیم `develop` دوباره build/deploy را علیه Nexus و SSH target قابل‌دسترس اجرا کنند.

## 0.6.10 (2026-04-28)
- متغیر رجیستری CI در ریشه به هاست زنده‌ی GitLab/Nexus هم‌راستا شد تا build jobهای اجراشده با shell دیگر در pipelineهای مستقیم `develop` به endpoint قدیمی رجیستری وصل نشوند.
- فایل مشترک `NuGet.config` و متغیر `NUGET_SOURCE` در CI ریشه به هاست زنده‌ی Nexus هم‌راستا شدند تا Docker build سرویس‌های backend پکیج‌های .NET را از feed قابل‌دسترس restore کند.

## 0.6.9 (2026-04-28)
- jobهای validation/deployment مربوط به ابزار سایت مستندات ریشه موقتاً از GitLab CI حذف شدند، اما کنترل‌های governance روی سورس مستندات باقی ماندند.
- stage بدون استفاده `docs` در لیست stageهای pipeline اصلی در زمان این تعلیق حذف شد.

## 0.6.8 (2026-04-24)
- job اعتبارسنجی ابزار سایت مستندات ریشه مقاوم شد؛ `.npmrc` صریح Nexus می‌سازد، `always-auth` سراسری را اعمال می‌کند و اگر lockfile ریشه موقتاً out-of-sync باشد از `npm ci` به `npm install` fallback می‌کند تا pipelineهای مستقیم `develop` قبل از اجرای build سرویس‌های متاثر در stage docs متوقف نشوند.
- اعتبارسنجی docs ریشه در merge request همچنان blocking ماند، اما روی pushهای مستقیم `develop` غیرمسدودکننده شد تا build image سرویس‌های backend در صورت lag موقت mirror وابستگی‌های docs ریشه ادامه پیدا کند.

## 0.6.7 (2026-04-24)
- ruleهای build در GitLab ریشه به‌روزرسانی شد تا push مستقیم روی `develop` که فایل‌های workflow مخزن (`.gitlab-ci.yml` / `.gitlab-ci-docs.yml`) را تغییر می‌دهد، بتواند build jobهای impacted یعنی `order-service` و `invoice-service` را دوباره trigger کند و بعد از fix شدن ruleهای CI، image تازه این سرویس‌ها ساخته شود.

## 0.6.6 (2026-04-23)
- قرارداد pipeline مستندات GitLab در ریشه اصلاح شد تا `deploy:ابزار سایت مستندات-main` فقط با همان `changes` مربوط به ورودی‌های docs وارد pipeline شود که `validate:ابزار سایت مستندات-build-main` را وارد می‌کند؛ در نتیجه push مستقیم به `develop` دیگر به‌خاطر dependency مفقود در `needs` در مرحله ساخت pipeline fail نمی‌شود.
- قرارداد CI سراسری شفاف شد: pushهای backend-only روی `develop` باید همچنان pipeline معتبر بسازند و بازاستقرار docs ریشه فقط وقتی خود ورودی‌های docs تغییر کرده‌اند خودکار بماند.

## 0.6.6 (2026-10-05)
- بررسی دستی Payment نیک‌پلاس اضافه شد تا درخواست توکن SEP با `HttpClient` دات‌نت داخل فضای شبکهٔ سرویس با probe شبکه مقایسه شود؛ این بررسی از نشانی مؤثر runtime استفاده می‌کند و فایل‌های probe را در پایان پاک می‌کند.

## 0.6.5 (2026-04-22)
- shim مربوط به bundler در ابزار سایت مستندات ریشه مقاوم‌تر شد تا build مستندات با layoutهای local یا hoisted برای `node_modules` باعث fail شدن pipeline نشود.
- stage `deploy` برای CI مستندات ریشه به‌صورت صریح در فایل include تعریف شد تا jobهای بازاستقرار خودکار بعد از mergeهای `develop` قابل زمان‌بندی بمانند.
- برای سایت docs ریشه در زمان deploy منطق retry روی HTTP check اضافه شد تا warm-up کوتاه کانتینر باعث failure کاذب نشود.
- job اعتبارسنجی docs ریشه به رجیستری npm داخلی Nexus متصل شد تا CI روی resolve مستقیم dependencyها به بیرون معطل نماند.
- وابستگی‌های ابزار سایت مستندات ریشه روی نسخه‌ی exact `3.7.0` pin شدند تا installهای CI/سرور دقیقاً با همان نسخه‌ای resolve شوند که داخل Nexus hosted preload شده است.
- job `validate:change-policy` در ریپوی ریشه فقط برای merge requestها نگه داشته شد تا pipelineهای بازاستقرار docs بعد از merge روی `develop` با diffهای governance سراسری بلاک نشوند.

## 0.6.4 (2026-04-22)
- artifact مستقل `docs-site/` برای ریپوی ریشه اضافه شد و مسیر عمومی سایت مستندات روی `http://198.51.100.155:4301` استاندارد شد.
- بازاستقرار خودکار ابزار سایت مستندات ریشه روی شاخه `develop` از طریق GitLab CI، sync با SSH و rebuild کانتینر روی سرور عملیاتی شد.

## 0.6.3 (2026-04-22)

- زمان pre-build در merge requestها کاهش یافت و اعتبارسنجی root ابزار سایت مستندات فقط وقتی اجرا می‌شود که ورودی‌های docs/site تغییر کرده باشند.
- صراحت governance در سطح مخزن حفظ شد: هر تغییر workflow در CI همچنان باید با version bump مخزن و به‌روزرسانی هم‌زمان global specها همراه باشد.

## 0.6.2 (2026-04-18)

- فعال‌سازی صریح pipelineهای `merge_request_event` به‌عنوان بخشی از قرارداد CI مخزن تا اعتبارسنجی MR به push pipelineهای feature branch وابسته نماند.
- استانداردسازی یک governance gate الزامی قبل از build که در صورت نبود version bump، docs update یا specs update موردنیاز، کل CI را fail می‌کند.
- سخت‌گیرانه‌تر شدن قاعده version governance: سرویس‌های تغییرکرده باید هم `*.csproj` و هم کلید نسخه‌ی `.env` واقعی خود را bump کنند و shared extensionهای تغییرکرده باید `*.csproj` خود را bump کنند.
- مرز مالکیت CI اصلاح شد: governance در root فقط برای source مربوط به monorepo است و `infrastructure/` و `../corevia-nikplus-ui/` باید CI/CD مستقل خودشان را نگه دارند.

## 0.6.1 (2026-04-13)

- قرارداد canonical برای نام‌گذاری service discovery در Consul اضافه شد: `Service.ID = nikplus-prd-online-shop-<service-name>-<port>`.
- `CheckID` مربوط به health check HTTP برای registrationهای runtime آنلاین‌شاپ به فرم مشتق‌شده از Consul یعنی `service:<Service.ID>` استاندارد شد.
- یک قاعده صریح برای runtime migration اضافه شد که کلیدهای consumer از نوع `ServiceDiscovery:Services:*` باید در app-config سرویس در Consul provision و verify شوند و فقط در `appsettings.json` محلی باقی نمانند.

## 0.5.0 (2026-04-09)

- workflow الزامی migration برای runtime متمرکز اضافه شد: audit فایل‌های local، cleanup، classification، verify دسترسی providerها، verify inject شدن در `IConfiguration`، verify service discovery و cleanup نهایی فایل‌های local.
- قرارداد no-silent-error برای `ConfigCenterExtension`، `SecretStoreExtension`، `ConfigLoaderExtension` و startup سرویس‌ها اضافه شد.
- الزام استفاده از shared `Logging` و `ErrorHandling` برای failureهای bootstrap/runtime متمرکز استاندارد شد.

## 0.4.0 (2026-04-08)

- اضافه شدن قرارداد الزامی runtime config/secret/discovery برای همه سرویس‌ها.
- استانداردسازی startup: اجرای `AddConfigLoaderExtension(...)` قبل از options binding.
- استانداردسازی قرارداد نام‌گذاری Consul (مسیرهای kebab-case) و نگاشت به کلیدهای PascalCase در `IConfiguration`.
- اضافه شدن نکات حاکمیتی Rubika bot shared extension در baseline اسناد overview/contracts/acceptance.

## 0.3.1 (2026-04-05)

- فایل‌های compose سرویس‌ها برای استفاده از شبکه‌های اشتراکی (`gateway`، `services`، `data`، `messaging`) با `external: true` یکسان‌سازی شدند.
- خطاهای دیپلوی ناشی از شبکه‌های از پیش‌ساخته سرور که labelهای compose ندارند، پیشگیری شد.

## 0.3.0 (2026-02-17)

- بازنگری baseline اسناد با نگاه service-logic-aware.
- یکپارچه‌سازی متن حاکمیتی مونو‌ریپو/نسخه‌گذاری با معماری.

## 0.2.0 (2026-02-17)

- تکمیل baseline سراسری اسناد (`overview`، `contracts`، `acceptance`).

## 0.1.0

- baseline اولیه اسناد سراسری.
