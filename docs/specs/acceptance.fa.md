# Monorepo Acceptance Spec (فارسی)

## حالت‌های اتصال SQL Server

- فقط با `SQLSERVER_HOST=server/Sepidar`، اتصال به `server\Sepidar`، دیتابیس `Sepidar01` و Integrated Security ساخته می‌شود.
- با host، port، user و password رفتار SQL Login حفظ می‌شود.
- user بدون password با خطای روشن credential ناقص متوقف می‌شود.

## دپلوی Push اعلان
- job دپلوی پوشه data پایدار را می‌سازد و `/data` را mount می‌کند؛ provisioning کلید مشتق‌شده Consul بر عهده workflow runtime-provider است.
- نسخه package ریشه با تغییر governance همگام است.

## بررسی اتصال SEP پرداخت نیک‌پلاس
- یک job دستی روی `main` فضای دیسک سرور، وجود proxy برای کانتینر Payment، نشانی خروجی مشاهده‌شده و پاسخ HTTP/status/error-code سپ را گزارش می‌کند.
- این بررسی درخواست توکن SEP با HTTP/1.1 و ارسال تکه‌ای را یک بار از میزبان و یک بار از داخل کانتینر Payment یا فضای شبکهٔ آن مقایسه می‌کند؛ محتوای پاسخ دور ریخته می‌شود و فقط اطلاعات وضعیت ثبت می‌شود.
- این بررسی یک probe کوچک .NET 9 را هم داخل image و فضای شبکهٔ Payment زنده اجرا می‌کند؛ probe از `HttpClient.PostAsJsonAsync` و نشانی مؤثر SEP برگرفته از override کانتینر، Consul و appsettings استفاده می‌کند.
- probe فقط host/path مقصد، HTTP status، status و error code سپ و وجود توکن را گزارش می‌کند؛ فایل‌های موقت در پایان job پاک می‌شوند و کانتینر سرویس restart نمی‌شود.
- فقط HTTP status، مقدارهای JSON مربوط به `status` و `errorCode` و وجود یا نبود توکن گزارش می‌شود؛ خود توکن نمایش داده یا باز نمی‌شود.
- بررسی فقط مقدارهای `BaseUrl` و `TokenPath` مربوط به SEP را از Consul می‌خواند و پیش از گزارش، اطلاعات کاربری و query احتمالی URL را می‌پوشاند.
- این job از شناسهٔ آزمایشی یکتا استفاده می‌کند، credential یا خود توکن را نمایش نمی‌دهد، صفحهٔ پرداخت را باز نمی‌کند، پرداخت را تأیید نمی‌کند و Payment یا Basket را restart نمی‌کند.

[English](./acceptance.md) | [فارسی](./acceptance.fa.md)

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

## Release Gate
- تا وقتی governance gate در pipeline مربوط به merge request موفق نشده باشد، merge نباید قابل اتکا تلقی شود.
- pipeline مربوط به merge request فقط برای validate کردن governance قبل از merge است و نباید jobهای build/deploy سرویس‌ها را اجرا کند.
- push مستقیم به `develop` باید stageهای governance را قبل از هر build/deploy اجرا کند.
- governance مربوط به root repository نباید جایگزین CI/CD مستقل `infrastructure/` یا `../corevia-nikplus-ui` شود.
- اگر برای سرویس، shared extension یا فایل‌های repository workflow که زیر حاکمیت monorepo هستند تغییر انجام شده ولی version/docs/specs لازم به‌روزرسانی نشده باشد، pipeline باید قبل از build fail شود.
- یک commit backend-only روی `develop` باید وقتی انتشار مستندات خارج از این ریپو انجام می‌شود هم pipeline معتبر بسازد.
- commit روی `develop` که منبع docs ریشه را تغییر می‌دهد باید کنترل‌های governance منبع را اجرا کند و job انتشار راه نیندازد.
- یک commit روی `develop` که ruleهای workflow سطح مخزن GitLab را fix می‌کند باید بتواند build job سرویس‌های impacted را هم ظاهر کند تا بدون یک commit صوری اضافه، image تازه آن سرویس‌ها build شود.
- سورس مستندات ریشه، تنظیمات Docusaurus و artifactهای deploy مربوط به `docs-site` باید در ریپو باقی بمانند و با تعلیق موقت CI حذف نشوند.
- Dockerfileها و composeهای سرویس‌های backend باید برای pull و base imageهای build از `nexus.example.invalid:8083` بدون scheme مربوط به HTTP/HTTPS استفاده کنند.
- اسکریپت‌های build/publish باید imageهای سرویس را روی رجیستری canonical داکر نکسوس با آدرس `nexus.example.invalid:8083` push کنند.
- Dockerfileهای backend باید build argument مربوط به `NUGET_SOURCE` را قبل از `dotnet restore` مصرف کنند و پیش‌فرض CI باید روی Nexus NuGet hosted endpoint باشد.
- Dockerfileهای backend باید برای cache شدن `dotnet restore` در تغییرات معمول source، قبل از restore فقط `*.csproj`، `Corevia.sln`، `global.json` و `NuGet.config` را کپی کنند.
- composeهای backend باید برای resolve شدن base imageها build argument مشترک `DOCKER_REGISTRY` را پاس بدهند.
- ابزار build داکر repository باید همه Dockerfileهای سرویس‌های backend، از جمله DidarSyncService را پوشش دهد.

- فایل‌های منبع مستندات ریشه باید در ریپو باقی بمانند و با تغییرات اپلیکیشن حذف نشوند.
- برای هر تغییر/مهاجرت runtime متمرکز:
  - audit `appsettings.json` و `.env` واقعی مستند شده باشد،
  - keyهای local بلااستفاده و duplicate حذف شده باشند،
  - keyهای config در Consul، secretها در Vault و discovery entryها در Consul با قرارداد نام‌گذاری درست ایجاد شده باشند،
  - دسترسی runtime providerها با credential/token واقعی verify شده باشد،
  - inject شدن مقادیر merge شده در `IConfiguration` تایید شده باشد،
  - failureهای bootstrap به‌صورت silent باقی نمانده باشند و با الگوهای shared لاگ/raise شوند،
  - حداقل یک smoke test واقعی برای endpoint وابسته به config/secret موفق باشد،
  - فایل‌های local بعد از migration بازبینی و اصلاح شده باشند.

## System Regression Gate
- config نهایی Compose همه سرویس‌های بک‌اند باید `json-file` با `max-size=20m` و `max-file=5` داشته باشد.
- فیلتر Production باید categoryهای پرحجم framework زیر Warning را حذف کند و Informationهای برنامه را نگه دارد.
- curl تشخیصی downstream سپیدار نباید در سطح Information ظاهر شود و در صورت فعال‌شدن Debug مقدار Authorization باید mask بماند.
- Auth flow stability (send/verify/resend/refresh)
- Cart and checkout consistency under concurrent user actions
- Invoice/reporting paging and ordering correctness

## Troubleshooting
- اگر محتوای فارسی ناقص بود، نسخه انگلیسی مرجع قطعی است.
- اختلاف محتوایی باید در همان تغییر اصلاح شود.

## Change Log
- 2026-04-18: اضافه شدن gate حاکمیتی CI برای merge request و الزام fail شدن pre-build pipeline در صورت نبود version/docs/spec updates.
- 2026-04-09: اضافه شدن baseline فارسی برای workflow مهاجرت runtime متمرکز و قواعد no-silent-error.
- 2026-04-08: حذف محتوای mirror انگلیسی از فایل فارسی و استانداردسازی ساختار فارسی.

## Ownership
- Platform Engineering

## Last Updated
- 2026-05-25

- 2026-08-05
