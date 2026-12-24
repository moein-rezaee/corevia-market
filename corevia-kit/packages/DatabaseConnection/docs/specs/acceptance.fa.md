[English](./acceptance.md)

# مشخصات پذیرش DatabaseConnection

## مرز پکیج
- Abstractions به Core یا هیچ‌کدام از پکیج‌های `Providers.*` رفرنس نمی‌دهد.
- Core فقط شامل نقطه‌ی ثبت واحد و منطق تشخیص موتور/تنظیمات است؛ این پروژه به هر دو پکیج `Providers.Postgres` و `Providers.SqlServer` رفرنس پروژه‌ای دارد تا در زمان ثبت بتواند به هرکدام متصل شود (یک مصرف‌کننده هرگز مستقیماً به پکیج‌های provider رفرنس نمی‌دهد).
- ساخت concrete connection string و extension ثبت EF Core (`UseNpgsql`/`UseSqlServer`) به‌ترتیب در `Providers.Postgres`/`Providers.SqlServer` قرار دارند.

## ثبت (Registration)
- با مقدار پیکربندی‌ای که به `Postgres` resolve شود (یا اصلاً هیچ کلید انتخاب provider تنظیم نشده باشد و از پیش‌فرض استفاده شود)، `AddCoreviaDatabase<TContext>` مقدار `TContext` را با `UseNpgsql` پیکربندی و ثبت می‌کند و هرگز اتصال SQL Server نمی‌سازد.
- با مقدار پیکربندی‌ای که به `SqlServer` resolve شود، `AddCoreviaDatabase<TContext>` مقدار `TContext` را با `UseSqlServer` پیکربندی و ثبت می‌کند و هرگز اتصال Postgres نمی‌سازد.
- یک سرویس مصرف‌کننده می‌تواند نام هر کلید پیکربندی و مقدار پیش‌فرض استفاده‌شده برای انتخاب provider و تنظیمات اتصال هر موتور را از طریق callback به نام `configureOptions` بازنویسی کند تا قرارداد پیکربندی تاریخی سرویس موجود را دقیقاً حفظ کند.

## رفتار Runtime
- assembly مربوط به migrations برای Postgres همیشه از `typeof(TContext).Assembly` تشخیص داده می‌شود، بنابراین migrationها در کنار پروژه‌ی واحد و ادغام‌شده‌ی Infrastructure/Database سرویس مصرف‌کننده باقی می‌مانند (یک سرویس می‌تواند دو پوشه‌ی `Migrations/` - یکی به‌ازای هر موتور - زیر همان یک پروژه نگه دارد، چون EF Core از تاریخچه‌ی migration یکپارچه بین providerها پشتیبانی نمی‌کند).
- `EnableRetryOnFailure` و (برای SQL Server) `CommandTimeoutSeconds` دقیقاً مطابق پروژه‌های `IdentityService.Infrastructure.Postgres`/`.SqlServer` پیش از مهاجرت اعمال می‌شوند.

## رفتار خطا
- Postgres: مقدار غایب/خالی `Host` یا `Database` پیش از هر تلاش برای اتصال، به‌صراحت از طریق `InvalidOperationException` خطا می‌دهد - این یک سخت‌گیری اعتبارسنجی جدید است که الگوی inline اصلی هرگز نداشت.
- SQL Server: نام‌کاربری تنظیم‌شده بدون رمزعبور به‌صراحت از طریق `InvalidOperationException` خطا می‌دهد، دقیقاً مطابق رفتار اصلی `SqlServerConnectionStringFactory`؛ خالی‌گذاشتن هر دو به Integrated Security برمی‌گردد.

## مستندسازی
- README و هر چهار spec دارای پیوندهای متقابل انگلیسی/فارسی هستند و شناسه‌های فعلی پکیج، محدوده، و الگوهای دستی‌ای که این پکیج جایگزین می‌کند را توصیف می‌کنند.

## آخرین به‌روزرسانی
- 2026-10-04
