[English](./corevia-sync-plugin-architecture-roadmap.md) | [Parent](../roadmap.fa.md)

# رودمپ معماری پلاگین Corevia Sync (نسخهٔ ایده‌آل)

## هدف نهایی / تعریف انجام‌شدن
- `corevia-sync` یک هستهٔ هگزاگونال کمینه است. هر سیستم همتا (Catalog، Order، Invoice، WooCommerce، Didar و بعداً بقیه) یک پکیج پلاگین کیت با موجودیت و جهت صریح است (‏`Source` می‌خواند، `Destination` می‌نویسد)؛ هر سرویس فقط پلاگین‌هایی را نصب می‌کند که استفاده می‌کند.
- موتور سینک در `Corevia.Kit.Sync.Core` است؛ پورت‌ها در `Corevia.Kit.Sync.Abstractions`؛ state روی `Corevia.Kit.Cache`.
- همهٔ سندهای بدهی فنی Sync بسته شده‌اند (فاز ۷ الزامی است): [تغییر نام کلیدهای پیکربندی](http://gitlab.example.invalid/corevia/corevia-sync/-/blob/develop/docs/decisions/config-key-renames.fa.md)، [بدهی پذیرش کیت](http://gitlab.example.invalid/corevia/corevia-sync/-/blob/develop/docs/decisions/kit-adoption-debt.fa.md)، [حذف کد مرده (کلیدهای مرده)](http://gitlab.example.invalid/corevia/corevia-sync/-/blob/develop/docs/decisions/dead-code-removal.fa.md) و [دفتر بدهی فنی مهاجرت](./migration-technical-debt-register.fa.md).
- چندمستاجری فصل جداست (فاز ۸) و بعد از بسته‌شدن بدهی‌ها برنامه‌ریزی می‌شود.

## لینک‌های رودمپ
- والد: [ورودی رودمپ Market](../roadmap.fa.md)
- قبلی: [رودمپ پذیرش DotNetArch](./dotnet-arch-adoption-roadmap.fa.md)
- بعدی: TBD
- وابسته به: [Corevia Standards](http://gitlab.example.invalid/corevia/corevia-standards/-/blob/develop/README.md)، [Corevia Bridge](http://gitlab.example.invalid/corevia/corevia-bridge/-/blob/develop/README.md)، پکیج‌های Corevia Kit، DotNetArch، [دفتر بدهی فنی](./migration-technical-debt-register.fa.md)
- به‌روزرسانی می‌کند: `corevia-sync`، `corevia-kit`

## Follows
```yaml
follows:
  corevia_standards: corevia-standards@0.1.0
  roadmap_governance: roadmap-governance-standard@0.1.0
  roadmap_pattern: roadmap.create-or-update@0.1.0
  phase_execution: roadmap-phase.execute@0.1.0
```

## هدف
کار Sync این است که هر سیستم را از راه سرویس‌های پلتفرم با هر سیستم دیگر همگام نگه دارد. ساختار تحویل‌شده توسط مهاجرت DotNetArch (لایه‌های ABP، یک پروژهٔ آداپتر برای هر سیستم همتا) گام اول است؛ این رودمپ آن را به هستهٔ کمینه با پلاگین تبدیل می‌کند تا اضافه‌کردن یک سیستم یعنی اضافه‌کردن یک پکیج و یک ورودی pipeline و بس.

## دامنه
- پورت‌ها و قرارداد پلاگین، موتور، پلاگین‌های سرویس‌های پلتفرم، پلاگین‌های WooCommerce و Didar، سرویس نازک، بستن بدهی فنی و سپس چندمستاجری به‌عنوان فصل جدا.

خارج از دامنه:
- انتشار، استقرار و تغییر Nexus یا production بدون gate جدا.
- حذف فاز E از مونوریپو (تأیید انسانی جدا).

## پیش‌نیازها
- ادغام شاخهٔ `migrate/abp-complete` و انتشار `Corevia.Kit.Cache` نسخه 1.2.0 (فاز ۱).
- ‏`corevia-standards`، ‏`corevia-bridge`، ‏`corevia-kit` و DotNetArch روی آخرین شاخه؛ درخت کاری تمیز.

## پیکربندی
- اجرای کنترل‌شده از `corevia-market/.corevia/operations/corevia-sync-plugin-architecture-roadmap-phase.values.yaml` استفاده می‌کند.
- چک‌لیست قابل‌تنظیم `corevia-market/docs/roadmaps/services/corevia-sync-plugin-architecture-checklist.yaml` است.
- انتشار، استقرار، تغییر بیرونی و commit/push gate جدا دارند.

## گیت تشخیص Pattern
Execution Pattern: `roadmap-phase.execute`
Execution Values: `corevia-market/.corevia/operations/corevia-sync-plugin-architecture-roadmap-phase.values.yaml`

پیش از اجرای هر فاز، عامل باید `corevia-run plan --pattern roadmap-phase.execute` را اجرا، فاز باز را گزارش و منتظر تأیید بماند.

## قرارداد حداقل Prompt
```text
Follow Corevia Standard and this roadmap. Plan the next open phase only and wait for approval before execution:
corevia-market/docs/roadmaps/services/corevia-sync-plugin-architecture-roadmap.fa.md
```

## اجرا / استفاده
- هر فاز را با `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/corevia-sync-plugin-architecture-roadmap-phase.values.yaml` شروع کنید.
- نقطهٔ ازسرگیری بعد از هر وقفه: اولین فازی که Status آن Complete نیست.

## اعتبارسنجی / راستی‌آزمایی
- برای هر فاز: build و تست، `dotnet-arch doctor`، ‏`service-migration.validate` برای `sync`، kit-drift و جفت‌های مستندات دوزبانه.

## عیب‌یابی
- پلاگینی که قابلیتی از کیت می‌خواهد که وجود ندارد (HTTP آگاه از status، helper مربوط به cron) اول یک کار کیت است؛ دور زدنش داخل سرویس مجاز نیست.

## تصمیم‌ها
- هگزاگونال: هسته فقط پورت‌ها را می‌شناسد؛ پلاگین فقط سیستم همتای خودش را.
- جهت برای هر موجودیت صریح است، نه برای هر سیستم (WooCommerce برای سفارش Source و برای محصول و وضعیت سفارش Destination است).
- پکیج‌های پلاگین بر اساس موجودیت جدا می‌شوند تا سرویس فقط آنچه لازم دارد بگیرد.
- چندمستاجری فصل جداست و بعد از بسته‌شدن بدهی فنی می‌آید.

## چک‌لیست
فهرست قابل‌تنظیم [corevia-sync-plugin-architecture-checklist.yaml](./corevia-sync-plugin-architecture-checklist.yaml) است.

## فازها

### فاز 1 - ادغام ساختار استاندارد و انتشار کش کیت
Status: شروع نشده (منتظر اجازهٔ مالک برای ادغام `migrate/abp-complete`)

Outcome:
- `corevia-sync` سپس `develop` و `main` درخت ABP شاخهٔ `migrate/abp-complete` (0.2.130) را دارند؛ `Corevia.Kit.Cache.* 1.2.0` روی Nexus منتشر شده تا CI بتواند restore کند.

Deliverables:
- شاخه‌های ادغام‌شده، `Corevia.Kit.Cache.* 1.2.0` منتشرشده، گراف و ردیف کاتالوگ تازه

Tasks:
- [ ] ادغام شاخهٔ `feature/cache-sync-primitives` در `corevia-kit` و انتشار Cache 1.2.0 (تأیید مالک)
- [ ] ادغام `migrate/abp-complete` در `develop` و `main` سرویس `corevia-sync` (تأیید مالک)
- [ ] تازه‌کردن گراف دانش (`knowledge-repository.graphify`) و ردیف کاتالوگ وضعیت
- [ ] حذف شاخهٔ منسوخ `migrate/dotnet-arch` در `corevia-sync` و `corevia-pos`

Acceptance:
- [ ] چک‌های ۱ و ۱۰ gate پاس؛ build و تست‌ها در CI سبز.

Verification:
- `dotnet build` و `dotnet test` سبز؛ `dotnet-arch doctor` بدون خطا؛ gate مهاجرت سرویس برای `sync`.

Evidence:
- خروجی تست، گزارش doctor، نسخهٔ پکیج‌های کیت و گزارش مالک.

### فاز 2 - Kit.Sync.Abstractions: پورت‌ها با جهت صریح
Status: شروع نشده

Outcome:
- پکیج کیتی که قرارداد پلاگین را تعریف می‌کند: `ISyncSource<T>` (می‌خواند)، `ISyncDestination<T>` (می‌نویسد)، خواندن رسید/وضعیت، پورت‌های state و lease و manifest پلاگین که موجودیت و جهت را اعلام می‌کند.

Deliverables:
- `Corevia.Kit.Sync.Abstractions` نسخه 1.0.0 با مستندات، مشخصات و تست دوزبانه

Tasks:
- [ ] تعمیم پورت‌های Woo-نام در `CoreviaSync.Domain` (`IWooCatalogWipe`، `IWooCatalogProjection*`) به پورت‌های قابلیت
- [ ] تعریف manifest پلاگین (سیستم، موجودیت، جهت، قابلیت‌ها) و بررسی هنگام شروع که pipeline یک منبع و یک مقصد نام می‌برد
- [ ] نوشتن مستندات و مشخصات پکیج به فارسی و انگلیسی همراه تست
- [ ] انتشار `Corevia.Kit.Sync.Abstractions` 1.0.0 (gate انتشار جدا)

Acceptance:
- [ ] هیچ کلاسی در abstractions نام WooCommerce، Didar یا سرویس Corevia را نمی‌آورد.

Verification:
- `dotnet build` و `dotnet test` سبز؛ `dotnet-arch doctor` بدون خطا؛ gate مهاجرت سرویس برای `sync`.

Evidence:
- خروجی تست، گزارش doctor، نسخهٔ پکیج‌های کیت و گزارش مالک.

### فاز 3 - Kit.Sync.Core: انتقال موتور سینک
Status: شروع نشده

Outcome:
- موتور (اجرای pipeline، diff، fingerprint، checkpoint، state تحویل، registryها، drain/retry) در `Corevia.Kit.Sync.Core` است؛ `Application` سرویس فقط ترکیب را نگه می‌دارد.

Deliverables:
- `Corevia.Kit.Sync.Core` همراه تست‌های characterisation و اثبات برابری

Tasks:
- [ ] اول تست‌های characterisation که رفتار امروز موتور را قفل کنند (۱۰۶ تست رفتاری پایه است)
- [ ] انتقال `CoreviaSyncService`، `ProductDiffService`، fingerprintها و منطق checkpoint و state تحویل با نگاشت دوبارهٔ namespace
- [ ] اجرای موتور روی سرویس‌های cache کیت (string، hash، set، lease)
- [ ] اثبات برابری: همان کلیدهای Redis، همان payloadهای JSON، همان نتیجه روی اجراهای ضبط‌شده

Acceptance:
- [ ] همهٔ تست‌های رفتاری روی موتور کیت پاس می‌شوند؛ یک اجرای ضبط‌شدهٔ production همان state را می‌سازد.

Verification:
- `dotnet build` و `dotnet test` سبز؛ `dotnet-arch doctor` بدون خطا؛ gate مهاجرت سرویس برای `sync`.

Evidence:
- خروجی تست، گزارش doctor، نسخهٔ پکیج‌های کیت و گزارش مالک.

### فاز 4 - پلاگین‌های سرویس‌های پلتفرم
Status: شروع نشده

Outcome:
- `Corevia.Kit.Sync.Providers.CatalogService` (Source محصول)، `.OrderService` (Destination پیش‌فاکتور) و `.InvoiceService` (وضعیت رسید) به‌صورت پکیج کیت، ساخته‌شده روی پکیج‌های typed `HttpApi.Client` همان سرویس‌ها.

Deliverables:
- سه پکیج پلاگین همراه تست‌های آداپتر

Tasks:
- [ ] اطمینان از اینکه هر سرویس `HttpApi.Client` منتشرشده دارد (Catalog، Order، Invoice) یا اضافه‌کردن کلاینت ناموجود
- [ ] انتقال سه آداپتر از `CoreviaSync.Infrastructure.*` به پکیج با حفظ تست‌های آداپتر
- [ ] ثبت آن‌ها با manifest تا سرویس فقط پلاگین‌های مصرفی‌اش را اضافه کند

Acceptance:
- [ ] `corevia-sync` برای این سه سیستم پروژهٔ آداپتر ندارد.

Verification:
- `dotnet build` و `dotnet test` سبز؛ `dotnet-arch doctor` بدون خطا؛ gate مهاجرت سرویس برای `sync`.

Evidence:
- خروجی تست، گزارش doctor، نسخهٔ پکیج‌های کیت و گزارش مالک.

### فاز 5 - پلاگین‌های WooCommerce و Didar، جدا بر اساس موجودیت
Status: شروع نشده

Outcome:
- `Corevia.Kit.Sync.Providers.WooCommerce` (کلاینت، auth، خطاها) با `.Products.Destination`، `.Orders.Source`، `.Orders.Destination` (به‌روزرسانی وضعیت)؛ `Corevia.Kit.Sync.Providers.Didar` با `.Products.Destination`، `.Invoices.Source`. مدل‌ها و mapperها داخل هر پلاگین می‌مانند (anti-corruption).

Deliverables:
- HTTP آگاه از status در کیت، پکیج‌های پلاگین WooCommerce و Didar، تست‌های قرارداد

Tasks:
- [x] گسترش کلاینت REST کیت با پاسخ آگاه از status (۴۰۰/۴۰۴/۴۲۹/۵xx، بدنه): به‌صورت `IHttpRestExchangeClient` در `Corevia.Kit.Http` 1.1.0 انجام شد و آداپترهای Woo و Didar از آن استفاده می‌کنند (کلاینت‌های typed برای WooCommerce/Didar گزینهٔ فاز پلاگین می‌ماند)
- [ ] قفل‌کردن رفتار فعلی Woo/Didar با تست‌های قرارداد پیش از جابه‌جایی (batching، AIMD، قواعد parent/child)
- [ ] انتقال آداپترها موجودیت به موجودیت؛ هر انتقال تست‌های آداپتر را سبز نگه می‌دارد
- [ ] انتقال jobهای نگهداری Woo (full reset، reconciliation) همراه پلاگین Woo

Acceptance:
- [ ] مشتری‌ای که فقط محصول سینک می‌کند هیچ کد سفارش یا فاکتوری نصب نمی‌کند.

Verification:
- `dotnet build` و `dotnet test` سبز؛ `dotnet-arch doctor` بدون خطا؛ gate مهاجرت سرویس برای `sync`.

Evidence:
- خروجی تست، گزارش doctor، نسخهٔ پکیج‌های کیت و گزارش مالک.

### فاز 6 - سرویس هستهٔ نازک
Status: شروع نشده

Outcome:
- `corevia-sync` میزبان، پیکربندی pipelineها و انتخاب پلاگین است؛ لایه‌های ABP می‌مانند (Domain.Shared، Domain، Application، Infrastructure، Api) ولی نازک‌اند.

Deliverables:
- `corevia-sync` نازک، `.net-arch/` به‌روز، گزارش‌های doctor، kit-drift و gate

Tasks:
- [ ] حذف پروژه‌های آداپتر و کد موتور از مخزن
- [ ] به‌روزرسانی `.net-arch/`، استثناهای profile، تست‌ها، مستندات و چک‌لیست رودمپ
- [ ] اجرای `dotnet-arch doctor`، gate مهاجرت سرویس و kit-drift

Acceptance:
- [ ] Doctor بدون خطا، kit-drift بدون یافته، gate سبز جز موارد نیازمند محیط مستقر.

Verification:
- `dotnet build` و `dotnet test` سبز؛ `dotnet-arch doctor` بدون خطا؛ gate مهاجرت سرویس برای `sync`.

Evidence:
- خروجی تست، گزارش doctor، نسخهٔ پکیج‌های کیت و گزارش مالک.

### فاز 7 - بستن بدهی‌های فنی (الزامی، بستن رودمپ را مسدود می‌کند)
Status: شروع نشده

Outcome:
- همهٔ موارد سندهای بدهی فنی بسته یا آگاهانه توسط مالک تاریخ‌گذاری مجدد شده‌اند: `corevia-sync/docs/decisions/config-key-renames.fa.md`، `corevia-sync/docs/decisions/kit-adoption-debt.fa.md`، `corevia-sync/docs/decisions/dead-code-removal.fa.md` (کلیدهای مرده) و دفتر `migration-technical-debt-register.fa.md`.

Deliverables:
- سندهای بدهی بسته‌شده، قالب‌های installer و پروفایل‌های مشتری با کلیدهای جدید، اثبات Docker و زنده

Tasks:
- [ ] تغییر نام کلیدهای پیکربندی با fallback اول-کلید-جدید-بعد-قدیم، بالا بردن `schemaVersion`، به‌روزرسانی قالب‌های installer و پروفایل‌های مشتری (ItPaj، Charmsho و بقیه) و حذف کلیدهای قدیم یک انتشار بعد
- [ ] حذف کلیدهای مرده از قالب‌های installer
- [x] افزودن helper مربوط به cron/interval به JobScheduling کیت و استفاده از آن: به‌صورت `CronSchedule` و گزینهٔ `Cron` در `Corevia.Kit.JobScheduling` 1.1.0 انجام شد
- [ ] رفع DA-D03 (کانتینر non-root) و DA-K02 (sync-over-async) و ثبت اثبات Docker و live

Acceptance:
- [ ] هیچ مورد بازی در سه سند تصمیم نمی‌ماند؛ دفتر، Sync را بسته نشان می‌دهد.

Verification:
- `dotnet build` و `dotnet test` سبز؛ `dotnet-arch doctor` بدون خطا؛ gate مهاجرت سرویس برای `sync`.

Evidence:
- خروجی تست، گزارش doctor، نسخهٔ پکیج‌های کیت و گزارش مالک.

### فاز 8 - فصل دوم - چندمستاجری
Status: شروع نشده (فصل جدا؛ فقط بعد از فاز ۷ و تصمیم مالک درباره‌ی نقشه‌راه SaaS Multi-Tenancy)

Outcome:
- یک استقرار CoreviaSync چند مستاجر را سرویس می‌دهد: هر مستاجر مجموعهٔ پلاگین، پیکربندی، secret، pipelineها و state خودش را دارد و از دیگران ایزوله است.

Deliverables:
- سند طراحی چندمستاجری، پیاده‌سازی و تست‌های ایزولاسیون

Tasks:
- [ ] مدل مستاجر: تشخیص شناسهٔ مستاجر (host، claim توکن یا پارامتر job)، رجیستری و چرخهٔ عمر مستاجر (ایجاد، تعلیق، حذف)
- [ ] ایزولاسیون: کلید cache یا دیتابیس Redis جدا برای هر مستاجر، مسیر Vault و prefix Consul جدا، قفل‌ها و checkpointهای جدا، بدون state مشترک قابل‌تغییر
- [ ] pipelineها و انتخاب پلاگین جدا برای هر مستاجر، محدودیت و تنظیم سرعت جدا (سهمیه‌های WooCommerce/Didar)
- [ ] مشاهده‌پذیری و audit برای هر مستاجر (لاگ، متریک، state تحویل، گزارش محصولات مشکل‌دار)
- [ ] مهاجرت نصب‌های تک‌مستاجری موجود (`customer-key` / `workflow-key` فعلی می‌شوند مستاجر پیش‌فرض)
- [ ] هماهنگی با نقشه‌راه SaaS Multi-Tenancy که رودمپ مادر به آن ارجاع می‌دهد (مدل ایزولاسیون داده، مالکیت چرخهٔ عمر مستاجر و scoping MCP هر مستاجر تصمیم معماری‌اند، نه الگوی drop-in)

Acceptance:
- [ ] دو مستاجر کنار هم با پلاگین‌های متفاوت اجرا می‌شوند و نمی‌توانند state یا قفل یکدیگر را ببینند (با تست اثبات می‌شود).

Verification:
- `dotnet build` و `dotnet test` سبز؛ `dotnet-arch doctor` بدون خطا؛ gate مهاجرت سرویس برای `sync`.

Evidence:
- خروجی تست، گزارش doctor، نسخهٔ پکیج‌های کیت و گزارش مالک.

### فاز 9 - بستن
Status: شروع نشده

Outcome:
- رودمپ بسته شد، کاتالوگ وضعیت و دفتر بدهی فنی به‌روز شد و گزارش مالک تحویل شد.

Deliverables:
- گزارش مالک، کاتالوگ وضعیت و دفتر بدهی فنی به‌روز

Tasks:
- [ ] به‌روزرسانی ردیف کاتالوگ وضعیت و لینک‌های رودمپ مادر
- [ ] تحویل گزارش مالک همراه درس‌ها
- [ ] بازگرداندن درس‌های عمومی تازه به patternهای corevia-standards

Acceptance:
- [ ] همهٔ فازهای قبلی Complete هستند.

Verification:
- `dotnet build` و `dotnet test` سبز؛ `dotnet-arch doctor` بدون خطا؛ gate مهاجرت سرویس برای `sync`.

Evidence:
- خروجی تست، گزارش doctor، نسخهٔ پکیج‌های کیت و گزارش مالک.

## سیاست به‌روزرسانی
- فایل‌های فارسی و انگلیسی را با هم ویرایش کنید؛ چک‌لیست فقط با شاهد تیک می‌خورد.

## تاریخچه
- ۲۰۲۶-۱۰-۱۰: ایجاد شد (معماری پلاگین ایده‌آل، بستن بدهی فنی به‌عنوان فاز الزامی، چندمستاجری به‌عنوان فصل جدا).

## مالکیت
مالک: Product Engineering.
