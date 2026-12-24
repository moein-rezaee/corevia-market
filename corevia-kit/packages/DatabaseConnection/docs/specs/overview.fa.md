[English](./overview.md)

# مشخصات بررسی کلی DatabaseConnection

## هدف
تعریف حوزه‌ی پکیج `Corevia.Kit.DatabaseConnection.*` برای ساخت connection string و انتخاب provider مربوط به EF Core برای دو موتور SQL مورد استفاده در Market: Postgres و SQL Server.

## مرز پکیج
- `Corevia.Kit.DatabaseConnection.Abstractions`
- `Corevia.Kit.DatabaseConnection.Core`
- `Corevia.Kit.DatabaseConnection.Providers.Postgres`
- `Corevia.Kit.DatabaseConnection.Providers.SqlServer`

## محدوده
- ساخت یک connection string معتبر برای Postgres یا SQL Server از روی تنظیمات تفکیک‌شده‌ی host/port/database/username/password.
- انتخاب و پیکربندی provider مناسب EF Core (`UseNpgsql`/`UseSqlServer`)، شامل تنظیمات خاص هر موتور که پیش از مهاجرت وجود داشت (migrations assembly، تلاش مجدد خودکار، زمان‌مهلت دستور برای SQL Server).
- یک نقطه‌ی ثبت واحد به نام `AddCoreviaDatabase<TContext>(IConfiguration, Action<CoreviaDatabaseOptions>?)`، به‌طوری که سرویس مصرف‌کننده هرگز بر اساس موتور شاخه‌بندی نکند و در نهایت به‌جای یک پروژه به‌ازای هر موتور، یک پروژه‌ی واحد Infrastructure/Database داشته باشد.
- مالکیت dependency-injection و یکپارچه‌سازی runtime متعلق به این حوزه است.

## خارج از محدوده
- هر نوع دغدغه‌ی اختصاصی Sepidar/ERP/فروشنده. یک انتزاع گسترده‌تر به نام «کانکتور یکپارچه‌ی سیستم‌های خارجی» که انتخاب فروشنده‌ی Sepidar/ERP را هم در بر بگیرد، صراحتاً بررسی و به‌عنوان انتزاع زودهنگام رد شد؛ الگوی Domain Port + Infrastructure Adapter که هم‌اکنون برای `SepidarRest`/`SepidarDB` استفاده می‌شود، همین حالا هم جداسازی صحیح برای تعویض فروشنده را بدون نیاز به یک لایه‌ی جدید در Kit فراهم می‌کند.
- آداپترهای Port-1 (داده‌های ERP) مانند `SepidarRest`/`SepidarDB` توسط این پکیج یکی نمی‌شوند: این‌ها همچنان آداپترهای واقعاً متفاوتی هستند (HTTP در برابر SQL مستقیم به یک پایگاه‌داده‌ی ثابتِ غیرقابل‌انتخاب فروشنده)، نه یک انتخاب provider.
- پشتیبانی از موتور سومِ SQL. محدوده عمداً به دو موتور فعلاً در حال استفاده محدود شده است.
- مالکیت یا تولید migrationهای EF Core؛ migrationها همچنان متعلق به پروژه‌ی DbContext سرویس مصرف‌کننده هستند (به بخش Acceptance برای راهنمای پوشه‌ی `Migrations/` به‌ازای هر موتور مراجعه کنید).
- سیاست‌های کسب‌وکاریِ خاص سرویس یا مالکیت اعتبارنامه‌های runtime/ترکیب محیط.

## جایگزینی (قاعده‌ی Kit-First)
- تابع `SqlServerConnectionStringFactory.Build(host, port, database, user, password)` از `shared/SqlServerConnection`، که پیش‌تر از طریق `ProjectReference` توسط `IdentityService.Infrastructure.SqlServer` و پروژه‌های `*.Infrastructure.SepidarDB` سرویس‌های `CustomerService`، `InvoiceService`، `CatalogService` و `OrderService` مصرف می‌شد.
- الگوی inline و بدون اعتبارسنجی ساخت connection string برای Postgres که توسط هر سرویس Postgres‌محور (`IdentityService.Infrastructure.Postgres`، `BasketService.Infrastructure.Postgres`، `DidarSyncService` و دیگران) تکرار می‌شد.
- خودِ الگوی «یک پروژه‌ی `Infrastructure.Postgres` + یک پروژه‌ی `Infrastructure.SqlServer` به‌ازای هر سرویس»، چرا که `AddCoreviaDatabase<TContext>` انتخاب provider EF را هم جذب می‌کند.

برای سابقه‌ی کامل این تصمیم، شامل بازنگری ۲۰۲۶/۱۰/۰۴ که انتخاب provider EF را به محدوده‌ی این پکیج اضافه کرد، به `docs/specs/market-shared-documentation-migration-audit.md` (بخش Pending Decisions) در ریشه‌ی مخزن مراجعه کنید.

## سازگاری
این حوزه‌ی پکیج جدید است؛ فضای‌نام عمومی قبلی‌ای برای حفظ سازگاری با آن وجود ندارد.

## آخرین به‌روزرسانی
- 2026-10-04
