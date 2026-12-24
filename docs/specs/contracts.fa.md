# Monorepo Contracts Spec (فارسی)

[English](./contracts.md) | [فارسی](./contracts.fa.md)

## احراز هویت SQL Server

- همه مصرف‌کننده‌های SQL در Market از یک قرارداد مشترک connection string استفاده می‌کنند.
- جفت کامل `SQLSERVER_USER` و `SQLSERVER_PASSWORD` از SQL Login استفاده می‌کند و password بدون user برای سازگاری قبلی مقدار `sa` را نگه می‌دارد.
- وقتی هر دو مقدار وجود ندارند Windows Integrated Security استفاده می‌شود.
- named instance شکل `server/Sepidar` یا `server\Sepidar` را می‌پذیرد، به backslash نرمال می‌شود و `SQLSERVER_PORT` به آن اضافه نمی‌شود.
- اتصال provider سپیدار و CDC در نبود `SQLSERVER_DB` از `Sepidar01` استفاده می‌کند.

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
- اگر code سرویس تغییر کند، version sourceهای همان سرویس باید در همان تغییر به‌روزرسانی شوند: هم `*.csproj` و هم کلید نسخه در `.env` واقعی سرویس.
- اگر code یک shared extension تغییر کند، version مربوط به `*.csproj` همان extension باید در همان تغییر bump شود.
- resolve شدن base-url وابستگی‌ها در consumerهای سرویس باید فقط با helperهای shared در `ServiceDiscoveryExtension` (به‌ویژه `ResolveBaseUrlOrThrow`) انجام شود.
- نوشتن resolver دستی/ad hoc داخل سرویس‌ها (مثل متد محلی `ResolveServiceBaseUrl(...)`) غیرمنطبق است.
- کلیدهای سکرت در Vault/Environment باید با فرم UPPER_CASE و تک‌underscore نام‌گذاری شوند (مثل `JWT_SECRET` و `VAULT_TOKEN`).
- انتخاب provider در SecretStore می‌تواند زیر کلیدهای PascalCase مربوط به `SecretStore` تعریف شود با baseline زیر:
  - `SecretStore:DefaultProvider=Vault`
- Vault mount جزو app-config سرویس نیست و نباید در `appsettings.json` سرویس یا app-config داخل Consul ذخیره شود.
- کلیدهای bootstrap برای دسترسی runtime به سکرت‌ها باید از environment تامین شوند:
  - `VAULT_MOUNT` (mount مربوط به KV v2، مثل `nikplus/online-shop`)
  - `SECRET_STORE_PATH` (مسیر service-scoped و relative به mount، مثل `prd/identity-service`)
  - `VAULT_ADDR`
  - `VAULT_TOKEN`
- کلیدهای bootstrap مربوط به config provider باید از environment تامین شوند:
  - `CONFIG_CENTER_PREFIX` با فرم `<company>/<project>/<environment>/<service>`، مثل `nikplus/online-shop/prd/identity-service`
  - `CONSUL_HTTP_ADDR`
  - `CONSUL_HTTP_TOKEN`
- `SECRET_STORE_PATH` نباید mount را دوباره تکرار کند؛ قرارداد mount و path از هم جدا هستند.
- `.env` باید با availability سکرت‌های live Vault و bootstrap آن sync باشد و configهای غیرحساس `appsettings.json` باید با app-config live در Consul sync باشند.
- کلید `secret-store/vault/mount` زیر prefix سرویس در Consul ممنوع است، چون بین Consul و Vault drift در bootstrap ایجاد می‌کند.
- هر repo سرویس باید manifest مربوط به runtime provider را نگه دارد و validator استاندارد Corevia را برای هر سرویس قبل از build/deploy اجرا کند.
- قرارداد نام‌گذاری Consul discovery:
  - `Service.Name` باید همان نام منطقی پایدار dependency برای مصرف‌کننده‌ها بماند (مثلاً `notification-service`).
  - `Service.ID` باید با فرمت استاندارد `nikplus-prd-online-shop-<service-name>-<port>` ثبت شود.
  - `CheckID` مربوط به health check HTTP باید فرم مشتق‌شده از خود Consul یعنی `service:<Service.ID>` را حفظ کند و فرم‌های ad hoc مجاز نیستند.
- قرارداد migration برای runtime متمرکز شامل این مراحل است:
  - audit فایل‌های runtime محلی پیش از migration،
  - حذف keyهای بلااستفاده یا duplicate،
  - انتقال configهای غیرحساس به Consul، secretها به Vault و metadataهای service discovery به Consul،
  - verify دسترسی providerها با credential/token واقعی runtime،
  - verify inject شدن مقادیر merge شده در `IConfiguration`,
  - بازبینی و اصلاح نهایی `appsettings.json` و `.env` بعد از migration.
- قرارداد ترتیب bootstrap:
  - `AddConfigLoaderExtension(...)` باید بعد از اضافه شدن base configuration sourceها و قبل از هر options binding یا registration وابسته به مقادیر متمرکز اجرا شود.
- قرارداد failure handling:
  - خطاهای provider/bootstrap نباید silent باشند،
  - keyهای الزامیِ missing، خطاهای `401/403`، mount/path/prefix نامعتبر و failureهای service discovery باید با پیام human-readable و non-sensitive raise شوند،
  - برای logging و error shaping باید از shared `Logging` و `ErrorHandling` استفاده شود.
- روی pushهای مستقیم به `develop` باید کنترل‌های governance منبع مستندات اجرا شوند، اما job انتشار مستندات نباید راه بیفتد.
- فایل‌های Markdown منبع مستندات ریشه نباید با تغییرات اپلیکیشن یا workflow حذف شوند.

## Run / Usage
- برای تصمیم‌گیری سریع از این نسخه فارسی استفاده کنید.
- برای جزئیات اجرایی کامل به نسخه انگلیسی لینک‌شده مراجعه کنید.

## Validation / Verification
- هم‌راستایی فارسی/انگلیسی باید در هر تغییر حفظ شود.
- صحت لینک زبان مقابل در هر دو فایل بررسی شود.

## Troubleshooting
- اگر محتوای فارسی ناقص بود، نسخه انگلیسی مرجع قطعی است.
- اختلاف محتوایی باید در همان تغییر اصلاح شود.

## Cross-Service Compatibility
- Gateway routes must stay aligned with downstream contracts.
- Frontend API mapping must stay aligned with gateway/downstream contracts.
- Shared bot integrations must expose abstraction-first contracts (client interface + factory + provider) so provider replacement does not break consumers.

## قرارداد لاگ Production
- تعریف Compose هر سرویس بک‌اند باید `logging.driver=json-file`، مقدار `logging.options.max-size=20m` و مقدار `logging.options.max-file=5` داشته باشد.
- فیلتر Production باید لاگ‌های پرحجم framework زیر سطح Warning را حذف کند، بدون اینکه Informationهای خود برنامه حذف شوند.
- بازسازی curl کامل downstream نباید در سطح Information انجام شود و نمایش Debug باید credential مربوط به Authorization را mask کند.

## CI Governance Contract
- pipelineهای `merge_request_event` باید برای merge validation فعال باشند؛ push pipeline به‌تنهایی جایگزین معتبر merge gate نیست.
- pipeline ریشه مخزن فقط باید source مربوط به monorepo آنلاین‌شاپ را govern کند. `infrastructure/` و `../corevia-nikplus-ui/` source repositoryهای مستقل هستند و باید CI/CD مستقل خودشان را حفظ کنند.
- pipeline مربوط به merge request فقط باید stageهای حاکمیتی را اجرا کند و نباید jobهای build/deploy سرویس‌ها را اجرا کند.
- push مستقیم به `develop` باید همان gate حاکمیتی pre-build را قبل از هر build/deploy اجرا کند.
- قبل از هر stage از نوع build/deploy باید یک governance gate اجرا شود و اگر version bump، docs update یا specs update لازم انجام نشده باشد کل pipeline را fail کند.
- تغییرات repository-level در CI/workflow باید هم‌زمان با global specs و project version metadata به‌روزرسانی شوند.
- imageهای job و service در CI باید از endpoint canonical خصوصی Nexus یعنی `nexus.example.invalid:8083` استفاده کنند. مسیرهای بازنشسته `192.0.2.2:8082`، `198.51.100.155:8082` و `18882` ممنوع هستند.
- CI/CD NotificationService باید storage پایدار Push را mount کند؛ کلید Consul بر اساس customer/environment توسط workflow runtime-provider provision می‌شود و مسیر مشتری در deploy script hardcode نمی‌شود.
- push مستقیم به `develop` باید وقتی انتشار مستندات خارج از این ریپو انجام می‌شود هم pipeline معتبر بسازد.
- push مستقیم به `develop` نباید job انتشار مستندات را اجرا کند.
- push مستقیم به `develop` که فایل‌های workflow سطح مخزن در GitLab را تغییر می‌دهد، می‌تواند build job سرویس‌های impacted را دوباره trigger کند تا بعد از fix شدن ruleهای CI، image تازه و قابل deploy سرویس‌ها همچنان ساخته شود.
- jobهای اعتبارسنجی و deploy مربوط به Docusaurus ریشه باید تا زمان revert صریح این تعلیق موقت در pipeline و specs، در CI غایب بمانند.
- فایل‌های سورس مستندات ریشه، تنظیمات Docusaurus و artifactهای `docs-site` نباید در زمان تعلیق حذف شوند.
- referenceهای image در Docker برای سرویس‌های backend باید بدون scheme نوشته شوند. پیش‌فرض pull و push از رجیستری canonical داکر Nexus با آدرس `nexus.example.invalid:8083` انجام می‌شود؛ `http://nexus.example.invalid:8081` فقط برای UI/API نکسوس و endpointهای HTTP مثل NuGet استفاده می‌شود. نمونه‌ی قدیمی Nexus مشتری‌محور روی `198.51.100.155` (با هر پورتی) بازنشسته و دیگر در دسترس نیست.
- Dockerfileهای backend باید build argument با نام `NUGET_SOURCE` داشته باشند و قبل از `dotnet restore` آن را روی `NuGet.config` مشترک اعمال کنند.
- restore ریشه‌ی CI از `http://192.0.2.2:8081/repository/nuget-group/index.json` استفاده می‌کند — آی‌پی خصوصی خود هاست پلتفرم، نه hostname عمومی `nexus.example.invalid`، چون job CI روی همون هاستی اجرا می‌شه که کانتینر Nexus روشه و hostname عمومی یه رفت‌وبرگشت اضافه‌ی hairpin NAT به همون ماشین تحمیل می‌کنه (به `docs/specs/changelog.md` بخش 0.6.43 مراجعه کنید). defaultهای build محلی (غیر CI)، که به `192.0.2.2` دسترسی ندارن، از endpoint عمومی Nexus NuGet استفاده می‌کنن: `http://nexus.example.invalid:8081/repository/nuget-group/index.json`.
- Dockerfileهای backend باید مرز cache مرحله restore را پایدار نگه دارند؛ قبل از `dotnet restore` فقط metadataهای solution/global و فایل‌های project کپی شوند و source کامل سرویس/shared فقط بعد از restore وارد image build شود.
- Dockerfileهای backend و build argهای compose باید برای base imageها از argument مشترک `DOCKER_REGISTRY` با پیش‌فرض رجیستری داکر Nexus یعنی `nexus.example.invalid:8083` استفاده کنند.
- buildهای محلی repository باید از `global.json` پیروی کنند و خانواده SDK دات‌نت ۹ را استفاده کنند تا با imageهای SDK داکر هم‌راستا بمانند.

- انتشار مستندات بخشی از قرارداد CI این ریپو نیست.
- فایل‌های Markdown منبع مستندات ریشه نباید حذف شوند.

## Change Log
- 2026-04-08: حذف محتوای mirror انگلیسی از فایل فارسی و استانداردسازی ساختار فارسی.

## Ownership
- Platform Engineering

## Last Updated
- 2026-05-25

- 2026-08-05
