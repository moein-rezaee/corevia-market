[English](./changelog.md)

# مشخصات تاریخچه تغییرات DatabaseConnection

## 2026-10-04
- پیاده‌سازی اولیه‌ی نسخه‌ی 1.0.0 از `Corevia.Kit.DatabaseConnection.{Abstractions,Core,Providers.Postgres,Providers.SqlServer}`، که تصمیم معلق ثبت‌شده در `docs/specs/market-shared-documentation-migration-audit.md` (شامل بازنگری ۲۰۲۶/۱۰/۰۴ آن که انتخاب provider EF را به محدوده اضافه کرد) را اجرایی می‌کند.
- `Providers.Postgres` الگوی inline و بدون اعتبارسنجی ساخت connection string برای Postgres که در سرویس‌های Market تکرار می‌شد را پورت می‌کند و اعتبارسنجی Host/Database را که هرگز نداشت، اضافه می‌کند.
- `Providers.SqlServer` رفتار `SqlServerConnectionStringFactory.Build` از `shared/SqlServerConnection` را دقیقاً پورت می‌کند (fallback به Integrated Security، اعتبارسنجی نام‌کاربری/رمزعبور).
- `Core` نقطه‌ی ثبت واحد `AddCoreviaDatabase<TContext>` را ارائه می‌دهد که provider پیکربندی‌شده را تشخیص می‌دهد و به سازنده‌ی connection string و ثبت EF Core (`UseNpgsql`/`UseSqlServer`) provider متناظر متصل می‌شود.

## یادداشت سازگاری
این حوزه‌ی پکیج جدید است؛ فضای‌نام عمومی قبلی‌ای برای حفظ سازگاری با آن وجود ندارد.
