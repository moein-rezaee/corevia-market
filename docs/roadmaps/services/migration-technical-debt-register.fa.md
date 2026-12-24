[English](./migration-technical-debt-register.md) | [Parent](../roadmap.fa.md)

# دفتر بدهی فنی مهاجرت

## هدف نهایی / تعریف انجام‌شدن
- هر بدهی فنی که مهاجرت سرویس‌ها (استخراج، DotNetArch/ABP، پذیرش کیت) باقی گذاشته اینجا با سند مالکش نوشته شده است؛ هیچ چیز بی‌صدا رد نمی‌شود.
- بدهی فقط وقتی از این دفتر حذف می‌شود که کار انجام شده و ساختار موقتی که دنبال می‌کرد پاک شده باشد.

## لینک‌های رودمپ
- والد: [ورودی رودمپ Market](../roadmap.fa.md)
- قبلی: [رودمپ پذیرش DotNetArch](./dotnet-arch-adoption-roadmap.fa.md)
- بعدی: [رودمپ معماری پلاگین Corevia Sync](./corevia-sync-plugin-architecture-roadmap.fa.md) (فاز ۷ آن بخش Sync را می‌بندد)
- وابسته به: فایل‌های `.corevia/operations/migration-followups.yaml` و `kit-drift.values.yaml` هر سرویس، ‏`dotnet-arch doctor`، ‏`service-migration.validate`

## هدف
بدهی‌های هر دوازده مخزن مهاجرت‌شده در یک جا جمع می‌شود تا سرویس‌به‌سرویس برنامه‌ریزی و بسته شوند، نه اینکه دوباره کشف شوند. در ۲۰۲۶-۱۰-۱۰ از مخزن‌ها روی `develop` گردآوری شد (Sync: شاخهٔ `migrate/abp-complete`).

## دامنه
واقعیت‌های هر سرویس در جدول زیر از مخزن‌ها خوانده شده است؛ جدول «نشانه‌ها» از اسکن متنی آمده و هنوز انسانی بررسی نشده.

## خلاصهٔ هر سرویس

| سرویس | هشدارهای doctor | استثناهای kit-drift | followup باز | یادداشت |
| --- | --- | --- | --- | --- |
| payment | DA-D03, DA-K04, DA-M05, DA-M09 | 2 (db-raw-provider-connection, jwt-own-bearer-registration) | 8 | - |
| sepidargateway | DA-D03, DA-K01, DA-K02, DA-K04, DA-M09 | 1 (swagger-own-openapi-wiring) | 17 | kit-gap: kit-gap-swagger-document-filter-hook |
| identity | DA-A04, DA-D03, DA-K02, DA-K03, DA-K04, DA-M05, DA-M09 | 2 (db-raw-provider-connection, jwt-own-bearer-registration) | 7 | kit-gap: kit-gap-jwt-standalone-validator, kit-gap-configloader-hostapplicationbuilder, kit-gap-logging-production-filters, kit-gap-health-capability |
| order | DA-A04, DA-D03, DA-K04, DA-M09 | 3 (error-own-exception-type, jwt-own-bearer-registration, package-reference:Microsoft.EntityFrameworkCore.SqlServer) | 14 | kit-gap: kit-gap-jwt-standalone-validator, kit-gap-integration-event-abstraction |
| invoice | DA-D03, DA-K04, DA-M09 | 2 (jwt-own-bearer-registration, package-reference:Microsoft.EntityFrameworkCore.SqlServer) | 12 | kit-gap: kit-gap-jwt-standalone-validator |
| customer | DA-A04, DA-D03, DA-K02, DA-K04, DA-M09 | 2 (jwt-own-bearer-registration, package-reference:Microsoft.EntityFrameworkCore.SqlServer) | 15 | kit-gap: kit-gap-jwt-standalone-validator |
| basket | DA-D03, DA-K04, DA-M09 | 3 (db-raw-provider-connection, jwt-own-bearer-registration, package-reference:Npgsql.EntityFrameworkCore.PostgreSQL) | 5 | kit-gap: kit-gap-jwt-standalone-validator |
| notification | DA-D03, DA-K04, DA-M09 | 1 (jwt-own-bearer-registration) | 6 | kit-gap: kit-gap-jwt-standalone-validator, kit-gap-configloader-hostapplicationbuilder, kit-scope-sms-and-push-extensions |
| otp | DA-D03, DA-K02, DA-K04, DA-M09 | 1 (jwt-own-bearer-registration) | 4 | kit-gap: kit-gap-jwt-standalone-validator |
| catalog | DA-D03, DA-K01, DA-K04, DA-M09 | 5 (db-raw-provider-connection, jwt-own-bearer-registration, package-reference:Microsoft.Data.SqlClient, package-reference:Microsoft.EntityFrameworkCore.SqlServer) | 8 | kit-gap: kit-gap-jwt-standalone-validator |
| gateway | DA-D03, DA-K01, DA-K04, DA-M09 | 0 | 14 | - |
| sync | CV-06, DA-D03, DA-K02 | 0 | 6 | - |

معنی هشدارهای doctor: ‏DA-A04 رابط‌های repository (async، CancellationToken، بدون نتیجهٔ IQueryable)، ‏DA-D03 اجرای کانتینر با root، ‏DA-K01 استفادهٔ `Console.Write*` برای تشخیص، ‏DA-K02 sync-over-async، ‏DA-K03 افشای IQueryable از Domain/Application، ‏DA-K04 ‏CORS با AllowAnyOrigin، ‏DA-M05 مستند بدون جفت فارسی/انگلیسی، ‏DA-M09 نبود snapshot ‏OpenAPI در `docs/api/`، ‏CV-06 نبود اثبات build داکر.

## بدهی‌های مشترک
- **اثبات build داکر (مورد E3 چک‌لیست، چک ۱۴ gate)** برای همهٔ سرویس‌ها نیست: daemon داکر در دسترس نبود و Nexus پلتفرم بدون اعتبارنامه ۴۰۱ می‌دهد. اعتبارنامه و builder لازم است.
- **اثبات زنده (چک ۲۰ gate)**: ثبت discovery و health محیط مستقر با Consul می‌خواهد؛ اسکن ایستا تمیز است.
- **DA-D03** (اجرای کانتینر با root) و **DA-K04** (CORS با هر origin) تقریباً در همهٔ سرویس‌ها هست: یک تصمیم مالک برای همه، بعد یک اصلاح برای هر سرویس.
- **`jwt-own-bearer-registration`** (kit-gap-jwt-standalone-validator) در همهٔ سرویس‌های دارای MCP هست: ‏`Corevia.Kit.JwtSecurity` validator مستقل ندارد. یک افزونه در کیت حدود ده استثنا را می‌بندد.
- **`db-raw-provider-connection`** (Payment، Identity، Basket، Catalog): bootstrap دیتابیس (CREATE DATABASE، مهاجرت‌های یک‌باره، انتظار اتصال) بیرون از `Corevia.Kit.DatabaseConnection` است؛ بررسی شود که کیت باید مالکش باشد یا نه.
- **استثناهای دیتابیس ثابت vendor یعنی SepidarDB** (Order، Invoice، Customer، Catalog) استدلال دارند و می‌مانند مگر کیت provider دیتابیس vendor بدهد.
- **مخزن‌های Gateway** (Gateway، SepidarGateway) یافته‌های امنیتی فهرست‌شده در فایل‌های followup خود را دارند؛ آیتم پذیرش کیت نیستند ولی باید زمان‌بندی شوند.
- **تازه‌کردن گراف** (`knowledge-repository.graphify`) بعد از هر ادغام و ردیف کاتالوگ وضعیت.
- **فاز E** (حذف مونوریپو) منوط به تکمیل Kit-drift و پوشش تست همهٔ سرویس‌هاست و تأیید انسانی جدا می‌خواهد.

## نشانه‌های ممیزی (تأییدنشده)
اسکن دنبال جاهایی گشت که ممکن است سرویس کاری را دستی انجام دهد که پکیج کیت از قبل دارد: ثبت `HttpClient` خام، حلقهٔ retry یا delay دست‌ساز، `Console.Write`، `TokenValidationParameters` دست‌ساز، نوع استثنای دست‌ساز، Redis مستقیم. بیرون از Sync (که حالا حذف شده) Redis مستقیم نیست. بقیه نیاز دارند انسان تصمیم بگیرد کدام کمبود کیت است، کدام حالت خاص موجه و کدام باید منتقل شود:

| سرویس | نشانه‌ها (باید بررسی شوند، تأییدشده نیستند) |
| --- | --- |
| payment | HttpClient registration in BankGateway.IranTarakonesh, BankGateway.Sep, Infrastructure; delay/retry in VerifyPaymentCommandHandler, PaymentPostProcessingRetryWorker |
| sepidargateway | HttpClient registration in Infrastructure |
| identity | HttpClient registration in Infrastructure; Console.Write in code (DA-K01 not flagged by doctor today) |
| order | HttpClient in Infrastructure, Infrastructure.SepidarRest, Api/Program.cs; delay/retry in the outbox hosted services, OrderSepidarSyncWorker, CreateOrder/CreateWalletTopUp handlers |
| invoice | HttpClient in Api/Program.cs, Infrastructure.SepidarRest, Infrastructure; delay/retry in PosServiceClient |
| customer | HttpClient in Api/Program.cs, Infrastructure.SepidarRest |
| basket | HttpClient in Infrastructure; delay/retry in CatalogServiceClient, CustomerServiceClient |
| notification | HttpClient in WebPushService and the PushNotificationExtension DI (Kit scope item SMS/Push is already recorded) |
| otp | HttpClient in Infrastructure |
| catalog | HttpClient in Infrastructure.SepidarRest and Api/Program.cs; SepidarDbRetryPolicy (own retry policy) |
| gateway | - |
| sync | موردی نمانده: HTTP مربوط به Woo و Didar، cron، لاگ worker و bootstrapper پیکربندی در ۲۰۲۶-۱۰-۱۰ روی کیت رفتند. کلاینت آگاه از status (‏`Corevia.Kit.Http` 1.1.0) برای ردیف‌های HttpClient سرویس‌های دیگر هم قابل استفاده است |

## Sync
در 0.2.130 بسته و در `corevia-sync/docs/decisions/` ثبت شد (‏`dead-code-removal`، ‏`adapter-structure`، ‏`kit-adoption-debt`، ‏`config-key-renames`). هنوز باز: بدهی‌های سه سند تصمیم، اثبات Docker، اثبات زنده، DA-D03 و DA-K02. در فاز ۷ [رودمپ معماری پلاگین Sync](./corevia-sync-plugin-architecture-roadmap.fa.md) زمان‌بندی شده‌اند.

## نحوهٔ استفاده از دفتر
۱. یک سرویس را انتخاب کنید، `migration-followups.yaml` آن و همین ردیف را باز کنید و واقعیت‌ها را تأیید کنید.
۲. نشانه‌ها را به followup تبدیل یا با دلیل ببندید.
۳. اصلاح را (برای هر سرویس یا مشترک) برنامه‌ریزی کنید، با pattern رودمپ اجرا کنید و وقتی واقعاً از بین رفت بدهی را از این دفتر حذف کنید.

## تاریخچه
- ۲۰۲۶-۱۰-۱۰: از مخزن‌ها ساخته شد (۱۲ سرویس از جمله Sync).

## مالکیت
مالک: Product Engineering.

## قواعد پیکربندی (تصمیم ۲۰۲۶-۱۰-۱۱، برای همهٔ سرویس‌ها)

- تغییر پیکربندی نباید نصبی را که الان کار می‌کند خراب کند. ‏KV در Consul تاریخچه ندارد و نوشتن در KV v2 ‏Vault کل مجموعه کلیدهای یک مسیر را عوض می‌کند، پس تغییر نام یا بازسازی به‌صورت مسیر نسخه‌دار تازه (‏`.../<service>/v2`) در هر دو ذخیره‌گاه عرضه می‌شود که با `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH` انتخاب می‌شود؛ برگشت یعنی برگرداندن همان دو تنظیم. اولین مورد: corevia-sync (‏`docs/decisions/config-key-renames.md`).
- آدرس‌ها (URL)، میزبان‌ها، پورت‌ها، نام کاربری، گذرواژه‌ها، توکن‌ها و شناسه/secret کلاینت‌ها در Vault می‌مانند؛ Consul فقط تنظیمات غیرحساس را نگه می‌دارد.
