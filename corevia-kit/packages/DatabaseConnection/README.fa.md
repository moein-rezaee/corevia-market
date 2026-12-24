[English](./README.md)

# Corevia Kit DatabaseConnection

## هدف
ساخت رشته‌اتصال (connection string) و انتخاب provider مربوط به EF Core را برای دو موتور SQL پشتیبانی‌شده‌ی یک سرویس «دارای ذخیره‌سازی اختصاصی» (own storage) فراهم می‌کند: Postgres و SQL Server. یک نقطه‌ی ثبت واحد به نام `AddCoreviaDatabase<TContext>` مقدار provider پیکربندی‌شده را تشخیص می‌دهد و provider مناسب EF Core را سیم‌کشی می‌کند، بنابراین سرویس مصرف‌کننده دیگر لازم نیست خودش بر اساس نوع موتور شاخه‌بندی کند.

## جایگزین چه چیزی می‌شود
این پکیج مقصد Kit-First برای دو مورد تکرار دستی (duplication) است که در `corevia-market` شناسایی شده‌اند:
- `shared/SqlServerConnection` (تابع `SqlServerConnectionStringFactory.Build(host, port, database, user, password)`)، که پیش‌تر از طریق `ProjectReference` توسط `IdentityService.Infrastructure.SqlServer` و پروژه‌های `*.Infrastructure.SepidarDB` سرویس‌های `CustomerService`، `InvoiceService`، `CatalogService` و `OrderService` تکرار می‌شد.
- الگوی inline و بدون اعتبارسنجی ساخت connection string برای Postgres
  (`$"Host={host};Port={port};Database={database};Username={username};Password={password}"`)
  که توسط هر سرویس Postgres‌محور (`IdentityService.Infrastructure.Postgres`، `BasketService.Infrastructure.Postgres`، `DidarSyncService` و دیگران) تکرار می‌شد. `Providers.Postgres` همان اعتبارسنجی Host/Database را اضافه می‌کند که نسخه‌ی inline هرگز نداشت.
- خودِ الگوی «یک پروژه‌ی `Infrastructure.Postgres` + یک پروژه‌ی `Infrastructure.SqlServer`»: `AddCoreviaDatabase<TContext>` انتخاب provider مربوط به EF (`UseNpgsql`/`UseSqlServer`) را هم جذب می‌کند، در نتیجه یک سرویس Port-2 («دارای ذخیره‌سازی اختصاصی») به‌جای دو پروژه‌ی موازی provider، به یک پروژه‌ی واحد `*.Infrastructure.Database` کاهش می‌یابد.

این پکیج هیچ شناختی از Sepidar، ERPها یا هر فروشنده‌ی دیگری ندارد؛ صرفاً یک ابزار خالص برای ساخت connection string و انتخاب provider EF برای دو موتور SQL مورد استفاده در Market است.

## محدوده
این README به انتخاب پکیج، پیکربندی، ثبت (registration)، رفتار خطا و سازگاری این حوزه می‌پردازد.

## پکیج‌ها
- `Corevia.Kit.DatabaseConnection.Abstractions` نسخه‌ی 1.0.0
- `Corevia.Kit.DatabaseConnection.Core` نسخه‌ی 1.0.0
- `Corevia.Kit.DatabaseConnection.Providers.Postgres` نسخه‌ی 1.0.0
- `Corevia.Kit.DatabaseConnection.Providers.SqlServer` نسخه‌ی 1.0.0

## پیش‌نیازها
- `Corevia.Kit.DatabaseConnection.Core` را رفرنس کنید (هر دو provider را به‌صورت transitive همراه می‌آورد).
- پیکربندی runtime (و اسرار، از طریق برنامه‌ی مصرف‌کننده) برای host/port/database/username/password موتور انتخابی را فراهم کنید.

## پیکربندی
`AddCoreviaDatabase<TContext>(configuration)` یک کلید انتخاب provider (به‌صورت پیش‌فرض `DatabaseProvider`) را می‌خواند که مقدار آن `Postgres` یا `SqlServer` است (غیرحساس به بزرگی/کوچکی حروف؛ `Sql`/`PostgreSql` هم پذیرفته می‌شوند). با پاس‌دادن یک callback به نام `configureOptions` به `AddCoreviaDatabase` می‌توانید این موارد را بازنویسی کنید:
- `ProviderConfigKeys` / `DefaultProvider` - اینکه کدام کلیدهای پیکربندی/متغیر محیطی موتور را انتخاب می‌کنند و در نبود آن‌ها چه مقداری پیش‌فرض باشد.
- `Postgres` / `SqlServer` (`DatabaseConnectionSettingsResolverOptions`) - فهرست مرتب کلیدهای fallback و مقادیر پیش‌فرض برای `Host`/`Port`/`Database`/`Username`/`Password` هر موتور. این دقیقاً همان مکانیزمی است که با آن یک سرویس موجود (مثلاً IdentityService که `IdentityDb:Provider` / `DB_PROVIDER` و کلیدهای تاریخی `POSTGRES_*` / `SQLSERVER_*` خودش را حفظ می‌کند) قرارداد پیکربندی دقیق فعلی‌اش را به‌جای تن‌دادن به نام کلیدهای جدید، حفظ می‌کند.
- `CommandTimeoutSeconds` (فقط SQL Server) و `EnableRetryOnFailure` (هر دو موتور).

## اجرا و استفاده
نقطه‌ی ثبت:
- `AddCoreviaDatabase<TContext>(IConfiguration, Action<CoreviaDatabaseOptions>? = null)`

بلوک‌های سطح پایین‌تر در صورت نیاز مستقیم مصرف‌کننده در دسترس هستند:
- `PostgresConnectionStringBuilder.Build` / `DbContextOptionsBuilder.UseCoreviaPostgres`
- `SqlServerConnectionStringBuilder.Build` / `DbContextOptionsBuilder.UseCoreviaSqlServer`

## رفتار خطا
- Postgres: مقدار خالی یا غایب `Host` یا `Database` پیش از هر تلاش برای اتصال، یک `InvalidOperationException` پرتاب می‌کند.
- SQL Server: تنظیم نام‌کاربری بدون رمزعبور یک `InvalidOperationException` پرتاب می‌کند (دقیقاً همان اعتبارسنجی اصلی `SqlServerConnectionStringFactory` حفظ شده است)؛ خالی‌گذاشتن هر دوی نام‌کاربری و رمزعبور به Integrated Security برمی‌گردد.

## سازگاری
پکیج جدید است؛ فضای‌نام عمومی قبلی‌ای برای حفظ سازگاری با آن وجود ندارد.

## اعتبارسنجی
- traversal پکیج را با `dotnet build Corevia.Kit.packages.proj` بسازید.
- مستندات را با `ruby .gitlab/ci/validate.rb documentation` اعتبارسنجی کنید.

## عیب‌یابی
پیش از تغییر کد مصرف‌کننده، provider تشخیص داده‌شده (نگاه کنید به خط کنسول `[Corevia.Kit.DatabaseConnection]` که هنگام ثبت صادر می‌شود)، بخش پیکربندی، و حضور مقادیر لازم Host/Database را بررسی کنید.

## مشخصات (Specs)
- [بررسی کلی](./docs/specs/overview.fa.md)
- [قراردادها](./docs/specs/contracts.fa.md)
- [پذیرش](./docs/specs/acceptance.fa.md)
- [تاریخچه تغییرات](./docs/specs/changelog.fa.md)

## تاریخچه تغییرات
- 2026-10-04: پیاده‌سازی اولیه‌ی `Corevia.Kit.DatabaseConnection.{Abstractions,Core,Providers.Postgres,Providers.SqlServer}`، که تصمیم معلق ثبت‌شده در `docs/specs/market-shared-documentation-migration-audit.md` را اجرایی می‌کند.

## مالکیت
- مهندسی پلتفرم
