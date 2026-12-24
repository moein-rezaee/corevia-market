[English](./contracts.md)

# مشخصات قراردادهای DatabaseConnection

## API عمومی
- `DatabaseProviderKind` (`Postgres`، `SqlServer`)
- `DatabaseConnectionSettings` (`Host`، `Port`، `Database`، `Username`، `Password`)
- `DatabaseConnectionSettingsResolverOptions` (فهرست مرتب کلیدهای fallback به‌ازای هر فیلد + مقادیر پیش‌فرض)
- `CoreviaDatabaseOptions` (`ProviderConfigKeys`، `DefaultProvider`، `Postgres`، `SqlServer`، `CommandTimeoutSeconds`، `EnableRetryOnFailure`)
- `AddCoreviaDatabase<TContext>(this IServiceCollection, IConfiguration, Action<CoreviaDatabaseOptions>? = null)` - نقطه‌ی ثبت واحد
- `PostgresConnectionStringBuilder.Build(DatabaseConnectionSettings)`
- `DbContextOptionsBuilder.UseCoreviaPostgres(DatabaseConnectionSettings, string migrationsAssemblyName, bool enableRetryOnFailure = true)`
- `SqlServerConnectionStringBuilder.Build(DatabaseConnectionSettings)`
- `DbContextOptionsBuilder.UseCoreviaSqlServer(DatabaseConnectionSettings, int commandTimeoutSeconds = 30, bool enableRetryOnFailure = true)`

## قرارداد پیکربندی
- انتخاب provider: اولین مقدار غیرخالی از میان `CoreviaDatabaseOptions.ProviderConfigKeys` (پیش‌فرض: `["DatabaseProvider"]`) موتور را تعیین می‌کند؛ مقادیر پذیرفته‌شده غیرحساس به بزرگی/کوچکی حروف هستند و شامل `Postgres`/`PostgreSql` و `SqlServer`/`Sql` می‌شوند. اگر هیچ‌کدام مقدار نداشتند، از `CoreviaDatabaseOptions.DefaultProvider` (پیش‌فرض: `Postgres`) استفاده می‌شود.
- تنظیمات اتصال: برای هرکدام از `Host`/`Port`/`Database`/`Username`/`Password`، اولین مقدار غیرخالی از فهرست `*Keys` متناظر در `CoreviaDatabaseOptions.Postgres`/`SqlServer` برنده است؛ در غیر این صورت از `*Default` متناظر استفاده می‌شود.
- یک سرویس مصرف‌کننده با استفاده از callback به نام `configureOptions`، مقادیر `ProviderConfigKeys`، `DefaultProvider`، `Postgres` و `SqlServer` را بازنویسی می‌کند تا نام‌های کلید پیکربندی و مقادیر پیش‌فرض تاریخی خودش را حفظ کند (مثلاً IdentityService کلیدهای `IdentityDb:Provider` / `DB_PROVIDER` و کلیدهای `POSTGRES_*` / `SQLSERVER_*` خودش را نگه می‌دارد).

## قرارداد رفتاری
- `AddCoreviaDatabase<TContext>` دقیقاً یک پیکربندی `DbContext` برای `TContext` ثبت می‌کند، با استفاده از connection string و provider EF Core موتور تشخیص‌داده‌شده. انواع provider مربوط به موتور انتخاب‌نشده هرگز ساخته نمی‌شوند و هیچ اتصالی به آن برقرار نمی‌شود.
- assembly مربوط به migrations برای Postgres همیشه `typeof(TContext).Assembly.GetName().Name` است، بنابراین migrationها در کنار پروژه‌ی واحد و ادغام‌شده‌ی Infrastructure/Database سرویس مصرف‌کننده باقی می‌مانند.
- `EnableRetryOnFailure` (پیش‌فرض `true`) سیاست تلاش مجدد خودکار در برابر خطاهای گذرا را برای هر provider فعال می‌کند؛ SQL Server علاوه بر آن `CommandTimeoutSeconds` (پیش‌فرض `30`) را هم اعمال می‌کند.
- در زمان ثبت، یک خط با پیشوند `[Corevia.Kit.DatabaseConnection]` در کنسول نوشته می‌شود که provider تشخیص‌داده‌شده، مقدار خام پیکربندی آن، و اینکه کدام کلید پیکربندی (یا مقدار پیش‌فرض) آن را تولید کرده را بیان می‌کند.

## قرارداد خطا
- `PostgresConnectionStringBuilder.Build` وقتی `Host` یا `Database` غایب یا خالی باشد، `InvalidOperationException` پرتاب می‌کند.
- `SqlServerConnectionStringBuilder.Build` وقتی `Host` یا `Database` غایب یا خالی باشد `ArgumentException`، و وقتی نام‌کاربری بدون رمزعبور تنظیم شده باشد `InvalidOperationException` پرتاب می‌کند (Integrated Security تنها زمانی استفاده می‌شود که هر دو خالی باشند).

## قرارداد سازگاری
این حوزه‌ی پکیج جدید است؛ فضای‌نام عمومی قبلی‌ای برای حفظ سازگاری با آن وجود ندارد.

## آخرین به‌روزرسانی
- 2026-10-04
