[English](./dotnet-arch-adoption-roadmap.md) | [Parent](../roadmap.fa.md)

# رودمپ مهاجرت سرویس‌ها به DotNetArch

## Endpoint / Definition of Done
- همهٔ سرویس‌های .NET کورویا (یازده سرویس) تحت کنترل DotNetArch هستند: `.net-arch/` دارند، چک‌لیست فعلی کامل است و `dotnet-arch doctor` صفر خطا و هشدار بدون توضیح گزارش می‌کند.
- استقلال برای هر سرویس برقرار است: حذف `.net-arch/` نه build، نه تست، نه Docker، نه CI، نه مستندات و نه MCP را می‌شکند و جذب ابزار هیچ فایل سورسی را تغییر نداده است.
- لاجیک کسب‌وکار تغییر نکرده است (build و تست حداقل برابر پایه؛ تست‌های حفظ لاجیک در صورت لزوم پاس).
- DotNetArch هر توانایی عمومیِ آموخته‌شده از سرویس‌ها را دارد (رجیستری دستور، plan/apply، `.net-arch/`، پروفایل‌ها، adopt/fix، اعتبارسنجی مستندات و پوشش) همراه با تست و مستند دوزبانه؛ و هیچ چیز خصوصی Corevia در آن نیست.
- چک‌لیست هر سرویس فهرستی زنده است و هر بار که بزرگ شد سرویس‌های قبلی back-fill شده‌اند.
- هر سرویس از layout v3 هم‌شکل ABP ‏(`src/`، `test/`، `etc/`) با پروژه‌های لایهٔ `Domain.Shared`، `Application.Contracts`، `HttpApi`، `HttpApi.Client` پیروی می‌کند (الزام پروفایل Corevia) و `dotnet-arch doctor` با استاندارد `abp` صفر خطا گزارش می‌دهد.

## Roadmap Links
- Parent: [Market Roadmap Entrypoint](../roadmap.fa.md)
- Previous: [Market Decomposition Master Roadmap](./market-decomposition-master-roadmap.fa.md)
- Next: TBD
- Depends On: [Corevia Standards](http://gitlab.example.invalid/corevia/corevia-standards/-/blob/develop/README.md), DotNetArch (`https://github.com/moein-rezaee/DotNetArch`), Corevia Kit packages
- Updates: all eleven .NET service repositories, DotNetArch

## Follows
```yaml
follows:
  corevia_standards: corevia-standards@0.1.0
  roadmap_governance: roadmap-governance-standard@0.1.0
  roadmap_pattern: roadmap.create-or-update@0.1.0
  phase_execution: roadmap-phase.execute@0.1.0
```

## Purpose
سرویس‌های ریپوی مستقل را یکی‌یکی تحت کنترل DotNetArch درمی‌آورد. هر سرویس یک فاز است؛ هر فاز همان چک‌لیست قابل‌تنظیم را اجرا می‌کند، ابزار را بهتر می‌کند و هر بار که چک‌لیست بزرگ شد سرویس‌های قبلی را back-fill می‌کند. ابزار عمومی و متن‌باز می‌ماند و موارد مخصوص Corevia در پروفایلی متعلق به corevia-standards است.

## Scope
- زیرساخت‌ها در DotNetArch (رجیستری دستور، plan/apply، `.net-arch/`، پروفایل‌ها، adopt/fix، اعتبارسنجی مستندات و پوشش در doctor).
- هم‌ترازی ابزار و پروفایل Corevia با ABP (layout v3، پروژه‌های لایه، مجموعه‌قاعدهٔ داخلی `abp`) و سپس مهاجرت دوبارهٔ Catalog روی آن.
- یک فاز جذب برای هر سرویس، به ترتیب زیر.
- جاروی نهایی، تأیید layout v3 در همهٔ سرویس‌ها و بستن.

خارج از دامنه:
- گروه‌بندی کیت‌ها.
- ماژول‌های استقرار، CI، graphify و تکمیل docs/swagger: به‌عنوان برنامه‌های آتی ثبت می‌شوند و فقط وقتی سرویس‌ها نیاز داشتند به ابزار اضافه می‌شوند.
- انتشار، استقرار، Nexus یا تغییر production بدون دروازهٔ جدا.
- حذف فاز E از مونوریپو (تأیید انسانی جدا).

## Prerequisites
- `corevia-standards`، `corevia-bridge` و DotNetArch روی آخرین شاخه‌ها؛ درخت کاری تمیز.
- هر یازده سرویس قبلاً به ریپوی مستقل مهاجرت کرده‌اند (تا 2026-10-07 انجام شده).

## Configuration
- اجرای کنترل‌شده از `corevia-market/.corevia/operations/dotnet-arch-adoption-roadmap-phase.values.yaml` استفاده می‌کند.
- چک‌لیست قابل‌تنظیم هر سرویس `corevia-market/docs/roadmaps/services/dotnet-arch-adoption-checklist.yaml` است.
- انتشار، استقرار، تغییر خارجی و commit/push دروازه‌های جدا دارند.

## Pattern Detection Gate
Execution Pattern: `roadmap-phase.execute`
Execution Values: `corevia-market/.corevia/operations/dotnet-arch-adoption-roadmap-phase.values.yaml`

پیش از اجرای هر فاز، agent باید `corevia-run plan --pattern roadmap-phase.execute` را اجرا کند، فاز باز را گزارش دهد و منتظر تأیید بماند.

## Minimum Prompt Contract
برای شروع در context خالی:

```text
Follow Corevia Standard and this roadmap. Plan the next open phase only and wait for approval before execution:
corevia-market/docs/roadmaps/services/dotnet-arch-adoption-roadmap.fa.md
```

## Run / Usage
- هر فاز را با `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/dotnet-arch-adoption-roadmap-phase.values.yaml` شروع کن.
- هر چرخه: (۱) آخرین شاخهٔ DotNetArch را به‌روز کن، (۲) آخرین شاخهٔ سرویس را به‌روز و تست کن، (۳) تغییرات را گزارش بده، (۴) چک‌لیست را تیک بزن، (۵) درس‌ها را برگردان و چک‌لیست را اصلاح کن.
- نقطهٔ ادامه پس از هر وقفه: اولین فازی که Status آن Complete نیست.

## Validation / Verification
- `corevia-standards/bin/corevia-run validate --pattern roadmap.create-or-update --values corevia-market/.corevia/operations/dotnet-arch-adoption-roadmap.values.yaml`
- `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/dotnet-arch-adoption-roadmap-phase.values.yaml`
- `ruby corevia-standards/validators/corevia-standards/validate.rb --target corevia-market --check-repo`

## Troubleshooting
- اگر doctor تخلفی پیدا کرد که تغییر کد کسب‌وکار می‌خواهد، بی‌صدا اصلاحش نکن: به‌عنوان استثنا ثبت کن یا از مالک بپرس (DEC-N007).
- اگر شکاف ابزار فاز سرویس را مسدود کرد، ابتدا در DotNetArch (عمومی و با تست) رفعش کن و بعد ادامه بده.

## Decisions
- `DEC-N001` مأموریت: ساخت، جذب، سنجش، استقرار و ارتقای میکروسرویس‌های Clean Architecture با CLI و MCP یکسان.
- `DEC-N002` استقلال: پروژهٔ تولیدشده یا جذب‌شده هرگز به ابزار وابسته نیست؛ حذف `.net-arch/` چیزی را نمی‌شکند؛ افزودن ابزار هیچ فایل سورسی را تغییر نمی‌دهد.
- `DEC-N003` بدون بخش خصوصی: هر چیز یا عمومی است و به DotNetArch اضافه می‌شود (Corevia از آن استفاده می‌کند) یا اصلاً اضافه نمی‌شود؛ موارد مخصوص Corevia در پروفایلی متعلق به corevia-standards هستند.
- `DEC-N004` یک رجیستری دستور هم CLI و هم MCP را تغذیه می‌کند؛ دستورهای تغییردهنده plan و بعد apply با خروجی ماشین‌خوان دارند.
- `DEC-N005` تنظیمات ابزار در `.net-arch/` (پروژه) و `~/.net-arch/` (سراسری)؛ اولویت ابزار < سراسری < پروژه؛ پروژه فقط تفاوت‌ها را نگه می‌دارد.
- `DEC-N006` state از روی سورس بازسازی‌پذیر است؛ `doctor` کشف می‌کند، `adopt` واقعیت را در state ثبت می‌کند، `fix` استاندارد را برمی‌گرداند؛ انحراف پذیرفته‌شده استثنا با دلیل است.
- `DEC-N007` حفظ لاجیک: ابزار فقط ساختار، پیکربندی، مستندات و متادیتا را تغییر می‌دهد و هرگز کد کسب‌وکار را، مگر با استثنای تأییدشده یا تست پوششی.
- `DEC-N008` جابه‌جایی ساختار پوشه‌ها (`src/`، `tests/`) گام جدا و اختیاری است و در هر سرویس آخر انجام می‌شود. در 2026-10-09 با DEC-N012 جایگزین شد.
- `DEC-N009` گروه‌بندی کیت‌ها خارج از این رودمپ است.
- `DEC-N010` قانون چرخه: هر چرخه آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز، تست و گزارش می‌کند، درس‌ها را به ابزار برمی‌گرداند و چک‌لیست را اصلاح می‌کند (سرویس‌های قبلی back-fill می‌شوند).
- `DEC-N011` (2026-10-09) ‏ABP مرجع ساختاری ابزار است (اسپک: `docs/specs/abp-alignment.fa.md` در DotNetArch). فریم‌ورک زمان اجرای ABP خارج از دامنه است (در Kitها می‌ماند)؛ handlerهای CQRS و business idها انحراف نیستند چون مجموعه‌قاعدهٔ داخلی دربارهٔ آن‌ها قاعده‌ای ندارد.
- `DEC-N012` (2026-10-09، جایگزین DEC-N008) ساختار هدف v3 است: ‏`src/`، `test/` (مفرد) و `etc/`. جابه‌جایی جزو هر مهاجرت سرویس است و با `dotnet-arch fix` طرح و اعمال می‌شود (DA-S06 از flat به v2، DA-A01 از v2 به v3).
- `DEC-N013` (2026-10-09) پروژه‌های لایه ‏`Domain.Shared`، `Application.Contracts`، `HttpApi`، `HttpApi.Client` برای ابزار اختیاری و در پروفایل Corevia الزامی‌اند (شدت error). لایه فقط وقتی وجود دارد که چیزی برایش هست: ابزار پروژهٔ لایه را همراه فایل‌هایی که به آن می‌روند می‌سازد (DA-A02، namespace ثابت، تست‌ها جابه‌جایی را اثبات می‌کنند) و هرگز لایهٔ خالی نمی‌گذارد (DA-A07، در پروفایل error)؛ لایهٔ خالی فقط انتخاب CLI است (`--empty`). agent روی MCP آنچه مربوط به لایه است را مهاجرت می‌دهد یا کاری نمی‌کند.
- `DEC-N015` (2026-10-09) مهاجرت کامل یعنی هر چیز در جای استانداردش با ارجاع‌های درست: فایل‌های متعلق به لایه به آنجا می‌روند، Compose به `etc/docker/` می‌رود، مدل‌های request/response در API در Application.Contracts هستند و هر سرویسِ دارای controller کلاینت تایپ‌دارش (`HttpApi.Client`) را دارد که `dotnet-arch fix` روی REST client کیت (بخش `client` پروفایل) تولید می‌کند و تست دارد. لایه‌ای که خالی بماند وجود ندارد.
- `DEC-N014` (2026-10-09) سرویس مالک چیزی است که منتشر می‌کند: اعلان مسیر gateway در خود سرویس و زیر `etc/` است و Gateway اعلان‌ها را جمع می‌کند؛ سرویس هرگز به Gateway وابسته نیست. نسخه‌های تکراری (`ocelot.<slug>.json` در ریشهٔ سرویس‌ها و کپی‌های خود Gateway) وقتی حذف می‌شوند که فاز Gateway آن را مجبور به خواندن فایل سرویس‌ها کند.

## Checklist
چک‌لیست هر سرویس در `dotnet-arch-adoption-checklist.yaml` است (گروه‌های A آماده‌سازی، B کشف، C جذب، D اصلاح، E راستی‌آزمایی، F گزارش). آیتم‌ها را همان‌جا اضافه یا کم کن؛ فاز بعدی لیست جدید را اجرا می‌کند و سرویس‌های قبلی back-fill می‌شوند.

## Phases

### Phase 0 - Foundations (Cycle Zero)
Status: Complete (2026-10-09; DotNetArch commit b88d92e on claude/exciting-fermi-b41fue)

Outcome:
- DotNetArch زیرساخت‌های عمومی را دارد که هر فاز سرویس به آن‌ها وابسته است.

Deliverables:
- آخرین شاخهٔ DotNetArch با رجیستری دستور، plan/apply، `.net-arch/`، مکانیسم پروفایل، adopt/fix و doctor گسترش‌یافته
- دفتر تصمیم و specهای دوزبانه برای موارد بالا

Tasks:
- [x] تصمیم‌های بنیادین DEC-N001..N010 در دفتر تصمیم ثبت شود (تأیید مالک در گفتگو 2026-10-09).
- [x] رجیستری واحد دستورها: یک تعریف برای هر عملیات، هم CLI و هم ابزارهای MCP را تغذیه کند (doctor، adopt، fix؛ مولدهای موجود در 11.7 رودمپ DotNetArch به آن می‌آیند).
- [x] قرارداد plan/apply (عملیات جدید؛ مولدها در 11.7): هر دستور تغییردهنده بتواند طرح ماشین‌خوان (`--json`) بدهد و فقط با `--apply` اعمال کند؛ حالت غیرتعاملی برای DevOps.
- [x] پوشهٔ `.net-arch/` (state پروژه، قواعد، ارجاع پروفایل، generated.lock) با `~/.net-arch/` سراسری و اولویت ابزار < سراسری < پروژه؛ فایل قدیمی `dotnet-arch.yml` همچنان خوانده شود.
- [x] مکانیسم پروفایل عمومی: `doctor` قواعد را از فایل پروفایل بخواند؛ هر بررسی مخصوص Corevia از ابزار حذف و به پروفایل Corevia (متعلق به corevia-standards) منتقل شود.
- [x] `adopt` (state از روی سورس، سورس دست‌نخورده) و `fix` (اول پیش‌نمایش) روی رجیستری ساخته شود؛ آزمون استقلال به تست‌های ابزار اضافه شود.
- [x] doctor با بخش‌های اعتبارسنجی مستندات و پوشش تست گسترش یابد؛ مستندات/spec ابزار در همان commit به‌روز شود.

Acceptance:
- [x] همهٔ کارهای زیرساخت روی آخرین شاخهٔ DotNetArch با تست سبز ادغام شده‌اند.
- [x] ابزار هیچ بررسی یا فایل مخصوص Corevia ندارد.

Verification:
- تست‌های unit/golden DotNetArch از جمله آزمون استقلال؛ اجرای `doctor` روی یک سرویس واقعی.

Evidence:
- hash commitهای DotNetArch، خروجی تست، گزارش doctor.

### Phase 0A - ABP Alignment of the Tool and Profile
Status: Complete (2026-10-09؛ DotNetArch 93e635f/9b36088، corevia-standards 774f22d/2d76174؛ روی Catalog راستی‌آزمایی شد)

Outcome:
- DotNetArch و پروفایل Corevia از استاندارد هم‌شکل ABP پیروی می‌کنند تا هر سرویس فقط یک بار به layout v3 با پروژه‌های لایه مهاجرت کند.

Deliverables:
- DotNetArch با layout v3، قاعده‌های `fix` ‏DA-A01/DA-A02، مجموعه‌قاعدهٔ داخلی و اختیاری `abp` ‏DA-A01..DA-A06 و تغییر شدت در سطح پروفایل، همراه با تست و مستند دوزبانه
- پروفایل corevia-standards که استاندارد abp را الزامی می‌کند، layout v3 را می‌پذیرد و اعتبارسنجی که مسیرهای v3 را می‌شناسد

Tasks:
- [x] تصمیم‌های DEC-N011..N014 ثبت و اسپک‌های DotNetArch اول به‌روز شد: ‏abp-alignment (پذیرفته‌شده)، تصمیم‌های D-25..D-29، نیازمندی‌های R-H1..H5، پذیرش AC-19..22، فاز ۱۲ رودمپ (اسپک‌محور).
- [x] چک‌لیست هر سرویس با آیتم‌های ABP (D8..D10 و E4) و تصمیم‌ها، Definition of Done و فاز ۱ رودمپ اصلاح شد.
- [x] DotNetArch: ‏layout v3 در مدل، `fix` ‏DA-A01 ‏(v2 به v3) و DA-A02 ‏(پروژه‌های لایه) و تست (12.2 و 12.3 رودمپ DotNetArch).
- [x] DotNetArch: مجموعه‌قاعدهٔ داخلی و اختیاری `abp` ‏DA-A01..DA-A06، `standards: [abp]`، تغییر شدت در سطح پروفایل و تست (12.4).
- [x] corevia-standards: پروفایل 1.1.0 استاندارد abp را با شدت error الزامی می‌کند (DA-A01/A02/A03/A06) و CV-09 ‏(اعلان مسیر زیر etc/gateway) را می‌افزاید؛ layout v3 پذیرفته شد (flat و v2 فقط تا انتقال سرویس)؛ اعتبارسنج مهاجرت مسیرهای v3، لایه‌های ABP و فایل‌های جابه‌جاشده بین پروژه‌های هم‌خانواده را می‌شناسد.
- [x] با `doctor --json` قبل و بعد روی یک ریپوی واقعی راستی‌آزمایی شد (Catalog: ‏doctor-abp.json با ۰ خطا).

Acceptance:
- [x] تغییرات ابزار روی آخرین شاخهٔ DotNetArch با تست سبز ادغام شده‌اند (Core ‏118، Cli ‏5، Mcp ‏14).
- [x] ابزار هیچ قاعدهٔ مخصوص Corevia ندارد؛ الزام‌های Corevia فقط در پروفایل هستند.

Verification:
- تست‌های unit/golden DotNetArch از جمله آزمون استقلال؛ اجرای `doctor` با استاندارد abp روی یک سرویس واقعی.

Evidence:
- hash commitهای DotNetArch، خروجی تست، گزارش‌های doctor.

### Phase 1 - Adopt Catalog
Status: In Progress (چرخهٔ ۱ Catalog را به layout v2 برد و چرخهٔ ۲ به layout v3 به سبک ABP با پروژه‌های لایه (1.3.4، gate ‏۲۲ پاس و ۰ رد)؛ باز: منتظر تصمیم مالک DA-D03/DA-K04، آیتم کد DA-K01، export ‏OpenAPI ‏DA-M09، اثبات Docker و بررسی زندهٔ ۲۰)

Outcome:
- `corevia-catalog` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (کامل‌ترین سرویس است (ارائه‌دهندهٔ Sepidar DB و REST، MCP، ۴۰ پکیج کیت)؛ سخت‌ترین موارد را زودتر به ابزار یاد می‌دهد.)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-catalog` و به‌روزرسانی آخرین شاخهٔ `corevia-catalog`
- گزارش doctor (قبل و بعد)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [x] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.
- [ ] مهاجرت دوبارهٔ ABP و موارد باقی‌مانده (انجام‌شده 2026-10-09، corevia-catalog 1.3.4: ۹۲ فایل جابه‌جا، ۵۰۶ تست بدون تغییر، doctor با ۰ خطا): با ابزار به‌روز `fix` ‏DA-A01 ‏(`tests/` به `test/`) و DA-A02 ‏(پروژه‌های لایه) اجرا شود، سپس DTO، ثابت‌ها و controllerها با namespace ثابت به پروژه‌های جدید بروند و اعلان مسیر gateway سرویس زیر `etc/` منتشر شود؛ build، ۵۰۶ تست و `doctor` با استاندارد abp سبز باشد. باقی‌مانده: DA-D03 و DA-K04 (تصمیم مالک)، DA-K01، DA-M09، اثبات Docker، بررسی زندهٔ ۲۰.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `Catalog` کامل است (فایل چک‌لیست).
- [ ] `CatalogService` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-catalog` صفر خطا؛ آزمون استقلال پاس؛ `service-migration.validate` پاس.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک، commit(های) ابزار در DotNetArch.

یادداشت پیشرفت، چرخهٔ ۳ (2026-10-09، تکمیل جایگاه‌های استاندارد):
- با `dotnet-arch fix` ‏(DA-A02، DA-A08، DA-A09) انجام شد، نه دستی: مدل‌های request/response در API به `Application.Contracts`؛ کلاینت تایپ‌دار `HttpApi.Client` روی REST client کیت تولید شد (۴۴ از ۴۵ route؛ دانلود Excel بایت خام است و کلاینت کیت string برمی‌گرداند، شکاف Kit) با ۵ تست؛ Compose با مسیرهای بازپایه‌شده به `etc/docker/` رفت؛ جای‌نگهدار خالی `HttpApi.Client` چرخهٔ ۲ اول حذف شد چون لایه فقط وقتی وجود دارد که چیزی برایش هست. ‏Catalog 1.3.5: ‏build با ۰ هشدار، ۵۱۱ تست (۵۰۶ بدون تغییر + ۵)، `dotnet format` تمیز، doctor با استاندارد abp با ۰ خطا (DA-A01..DA-A09 پاس)، gate ‏۲۲ پاس و ۰ رد و فقط بررسی زنده باز. پروفایل Corevia نسخهٔ 1.4.0 ‏DA-A08/DA-A09 را error می‌کند و REST client کیت را برای تولیدکننده نام می‌برد.
- پیگیری Kit: ‏REST client پشتیبان بایت خام تا دانلودها هم در کلاینت‌های تایپ‌دار بیایند.

یادداشت پیشرفت، چرخهٔ ۲ (2026-10-09، مهاجرت دوبارهٔ ABP):
- ‏`dotnet-arch fix --rules=DA-A01,DA-A02 --apply` پوشهٔ `test/` و چهار پروژهٔ لایه را ساخت؛ گام مهاجرتی enumها را به `Domain.Shared`، DTO/command/query/صفحه‌بندی را به `Application.Contracts`، controllerها و مدل‌های HTTP را به `HttpApi` برد (namespaceها ثابت؛ `HttpApi.Client` ساخته نشد چون کلاینت تایپ‌دار وجود ندارد، پس آن لایه وجود ندارد)، اعلان مسیر gateway به `etc/gateway/` رفت و مرحلهٔ restore در Dockerfile پروژه‌های جدید را فهرست می‌کند. بعداً خود ابزار همین جابه‌جایی را انجام داد (DA-A02 مبتنی بر محتوا: روی وضعیت v2 در Catalog با ۰ هشدار build می‌شود و ۵۰۶ تست پاس می‌شود؛ فقط controllerها می‌مانند تا یک فایل رابط/پیاده‌سازی جدا شود). ‏build با ۰ هشدار، ۵۰۶ تست پاس، `dotnet format` تمیز، doctor با استاندارد abp با ۰ خطا (DA-A01..A06 پاس)، gate ‏`service-migration.validate --run-build --run-tests` با ۲۲ پاس و ۰ رد و فقط بررسی ۲۰ ‏evidence-required.
- درس‌های برگشتی: ‏12.7 در DotNetArch (closure جابه‌جایی فایل و حالت split فایل)، 12.9 ‏(بررسی مرحلهٔ restore در Dockerfile)، مرجع framework ‏ASP.NET Core برای HttpApi؛ اعتبارسنج حالا لایه‌های ABP و جابه‌جایی بین پروژه‌ها را می‌شناسد.
- هنوز باز در Catalog: ‏DA-D03 و DA-K04 ‏(تصمیم مالک)، DA-K01 ‏(کد)، DA-M09 ‏(host در حال اجرا)، اثبات Docker برای commit نهایی (اعتبارنامهٔ Nexus)، بررسی زندهٔ ۲۰ و کلاینت تایپ‌دار (قابلیتی برای برنامه‌ریزی، نه لایه‌ای برای ساختن).

یادداشت پیشرفت، چرخهٔ ۱ (2026-10-09):
- ریپوی Catalog: ‏`.net-arch/` جذب شد (هیچ فایل سورسی تغییر نکرد)؛ نسخه‌های مرکزی پکیج، هشدار به‌عنوان خطا، پروژهٔ تست Domain، `.editorconfig` و یک‌بار قالب‌بندی whitespace اعمال شد؛ پروژه‌ها به `src/` و تست‌ها به `tests/` رفتند و هر مسیر با `dotnet-arch fix` بازنویسی شد. ۵۰۶ تست پاس (۵۰۴ + ۲)، build در Release بدون هشدار، lint و بررسی نسخه/مستندات CI به‌صورت محلی پاس، هشدار doctor از ۸ به ۴، خطا صفر.
- ‏`service-migration.validate --run-build --run-tests`: ‏۲۲ پاس، ۰ رد، فقط بررسی ۲۰ (اثبات زندهٔ runtime) evidence-required می‌ماند. اعتبارسنج Standards نگاشت مسیر layout v2 را یاد گرفت (بررسی‌های ۲ و ۸)؛ گراف دانش Catalog تازه شد.
- هنوز باز: ‏DA-D03 و DA-K04 ‏(تصمیم مالک، فهرست امنیتی)، DA-K01 ‏(تغییر کد با تست)، DA-M09 ‏(به host در حال اجرا نیاز دارد)، اثبات build داکر برای commit نهایی (به اعتبارنامهٔ Nexus نیاز دارد) و بررسی زندهٔ ۲۰.
- درس‌های برگشتی به ابزار (DotNetArch): اصلاح پیش‌فرض `.editorconfig` بدون قاعده است (مجموعهٔ کامل قاعده lint را روی کد موجود رد می‌کرد)؛ fixerها باید بدون تعارض با هم اجرا شوند (نسخه‌های مرکزی + پروژهٔ تست جدید)؛ جابه‌جایی layout باید path literal در کد تست و مقادیر YAML را هم بازنویسی کند؛ شکست lint پایه (۲۶۹۳ یافته) باید به check در doctor و fixer اختیاری قالب‌بندی تبدیل شود.
- Evidence: ‏`corevia-catalog/docs/evidence/dotnet-arch-adoption.md`، `docs/evidence/dotnet-arch/doctor-*.json`.

### Phase 2 - Adopt Gateway
Status: In Progress (چرخهٔ ۱ Gateway را با ابزار و فقط ساختاری به layout v3 ABP برد، نسخهٔ 1.3.0، گیت‌وی ۲۱ پاس و ۰ شکست با build و تست، ۵۸ تست؛ پروفایل `folder_moves` گرفت (ocelot به etc/gateway، DA-A12). باز: تصمیم‌های مالک DA-D03/DA-K04، DA-K01، DA-M09، اثبات Docker، بررسی زندهٔ ۲۰، و تجمیع فایل‌های `etc/gateway/` خود سرویس‌ها هر وقت منتشر شوند)

Outcome:
- `corevia-gateway` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (شکل کاملاً متفاوت (پراکسی Ocelot، داده‌ی مسیرها، بدون دامنه) و قانون حفظ لاجیک؛ عمومی بودن blueprint را ثابت می‌کند.)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-gateway` و به‌روزرسانی آخرین شاخهٔ `corevia-gateway`
- گزارش doctor (قبل و بعد)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `Gateway` کامل است (فایل چک‌لیست).
- [ ] `Gateway` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-gateway` صفر خطا؛ آزمون استقلال پاس؛ `service-migration.validate` پاس.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک، commit(های) ابزار در DotNetArch.

### Phase 3 - Adopt Payment
Status: In Progress (چرخهٔ ۱ Payment را با ابزار و فقط ساختاری به layout v3 ABP برد، image 1.0.58، 255 tests، gate ‏22 پاس / 0 شکست با build و تست؛ controllerها در Api ماندند (مستقیم از port مخزن استفاده می‌کنند)؛ دو action کلاینت به‌عنوان مورد دستی ثبت شد. باز: تصمیم‌های مالک DA-D03/DA-K04، DA-M09، اثبات Docker، بررسی زندهٔ ۲۰)

Outcome:
- `corevia-payment` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (باز هم متفاوت (درگاه‌های بانکی به‌صورت پروژه‌های جدا، دو پروژهٔ infrastructure).)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-payment` و به‌روزرسانی آخرین شاخهٔ `corevia-payment`
- گزارش doctor (قبل و بعد)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `Payment` کامل است (فایل چک‌لیست).
- [ ] `PaymentService` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-payment` صفر خطا؛ آزمون استقلال پاس؛ `service-migration.validate` پاس.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک، commit(های) ابزار در DotNetArch.

### Phase 4 - Adopt SepidarGateway
Status: In Progress (چرخهٔ ۱ SepidarGateway را با ابزار و فقط ساختاری به layout v3 ABP برد، 1.3.0، 141 tests، gate ‏21 پاس / 0 شکست با build و تست؛ منطق حفظ شد (۳۵ از ۳۵ فایل C# جز فاصله یکسان)؛ CV-09 استثنای پذیرفته است (خودش گیت‌وی است). باز: تصمیم‌های مالک DA-D03/DA-K04، DA-M09، اثبات Docker، بررسی زندهٔ ۲۰)

Outcome:
- `corevia-sepidargateway` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (سرویس با قانون حفظ لاجیک و رفتار احراز هویت خارجی که هرگز نباید عوض شود.)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-sepidargateway` و به‌روزرسانی آخرین شاخهٔ `corevia-sepidargateway`
- گزارش doctor (قبل و بعد)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `SepidarGateway` کامل است (فایل چک‌لیست).
- [ ] `SepidarGateway` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-sepidargateway` صفر خطا؛ آزمون استقلال پاس؛ `service-migration.validate` پاس.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک، commit(های) ابزار در DotNetArch.

### Phase 5 - Adopt Identity
Status: In Progress (چرخهٔ ۱ Identity را با ابزار و فقط ساختاری به layout v3 ABP برد، image 1.0.55، 289 tests، gate ‏23 پاس / 0 شکست, 0 باز با build و تست؛ controllerها در Api ماندند (نوع‌هایی که بدون تغییر کد جابه‌جا نمی‌شوند)؛ کلاینت actionهای بایت خام و غیر-Contracts را رد می‌کند. باز: تصمیم‌های مالک DA-D03/DA-K04، DA-M09، اثبات Docker، بررسی زندهٔ ۲۰)

Outcome:
- `corevia-identity` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (بیشترین تعداد slice؛ کد governance مربوط به MCP محلی کپی شده است (کاندیدای کیت مشترک Mcp).)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-identity` و به‌روزرسانی آخرین شاخهٔ `corevia-identity`
- گزارش doctor (قبل و بعد)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `Identity` کامل است (فایل چک‌لیست).
- [ ] `IdentityService` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-identity` صفر خطا؛ آزمون استقلال پاس؛ `service-migration.validate` پاس.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک، commit(های) ابزار در DotNetArch.

### Phase 6 - Adopt Order
Status: In Progress (چرخهٔ ۱ Order را با ابزار و فقط ساختاری به layout v3 ABP برد، 1.3.4، 365 tests، gate ‏22 پاس / 0 شکست با build و تست؛ controllerها در Api ماندند (port ‏ICustomerResolver). باز: تصمیم‌های مالک DA-D03/DA-K04، DA-M09، اثبات Docker، بررسی زندهٔ ۲۰)

Outcome:
- `corevia-order` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (شکل استاندارد؛ مسیر تکرارپذیر را راستی‌آزمایی می‌کند.)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-order` و به‌روزرسانی آخرین شاخهٔ `corevia-order`
- گزارش doctor (قبل و بعد)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `Order` کامل است (فایل چک‌لیست).
- [ ] `OrderService` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-order` صفر خطا؛ آزمون استقلال پاس؛ `service-migration.validate` پاس.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک، commit(های) ابزار در DotNetArch.

### Phase 7 - Adopt Invoice
Status: In Progress (چرخهٔ ۱ Invoice را با ابزار و فقط ساختاری به layout v3 ABP برد، 1.1.3، 328 tests، gate ‏20 پاس / 2 شکست (checks 3 و 8) با build و تست؛ دو شکست از این مهاجرت نیست: مونوریپو بعد از baseline استخراج یک commit قابلیت تازه برای Invoice گرفته (‏9c403dd7، تسویهٔ مانده فاکتور بعد از رسید، ۲۰۲۶-۱۰-۰۸)؛ انتقالش کد کسب‌وکار را عوض می‌کند و منتظر مالک است. باز: تصمیم‌های مالک DA-D03/DA-K04، DA-M09، اثبات Docker، بررسی زندهٔ ۲۰)

Outcome:
- `corevia-invoice` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (شکل استاندارد.)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-invoice` و به‌روزرسانی آخرین شاخهٔ `corevia-invoice`
- گزارش doctor (قبل و بعد)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `Invoice` کامل است (فایل چک‌لیست).
- [ ] `InvoiceService` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-invoice` صفر خطا؛ آزمون استقلال پاس؛ `service-migration.validate` پاس.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک، commit(های) ابزار در DotNetArch.

### Phase 8 - Adopt Customer
Status: In Progress (چرخهٔ ۱ Customer را با ابزار و فقط ساختاری به layout v3 ABP برد، 1.4.2، 486 tests، gate ‏22 پاس / 0 شکست با build و تست؛ controllerها در Api ماندند (متدهای extension ‏SortFieldMapper). باز: تصمیم‌های مالک DA-D03/DA-K04، DA-M09، اثبات Docker، بررسی زندهٔ ۲۰)

Outcome:
- `corevia-customer` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (شکل استاندارد.)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-customer` و به‌روزرسانی آخرین شاخهٔ `corevia-customer`
- گزارش doctor (قبل و بعد)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `Customer` کامل است (فایل چک‌لیست).
- [ ] `CustomerService` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-customer` صفر خطا؛ آزمون استقلال پاس؛ `service-migration.validate` پاس.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک، commit(های) ابزار در DotNetArch.

### Phase 9 - Adopt Basket
Status: In Progress (چرخهٔ ۱ Basket را با ابزار و فقط ساختاری به layout v3 ABP برد، 1.1.73، 154 tests، gate ‏22 پاس / 0 شکست با build و تست؛ controllerها به HttpApi رفتند. باز: تصمیم‌های مالک DA-D03/DA-K04، DA-M09، اثبات Docker، بررسی زندهٔ ۲۰)

Outcome:
- `corevia-basket` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (شکل استاندارد کوچک.)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-basket` و به‌روزرسانی آخرین شاخهٔ `corevia-basket`
- گزارش doctor (قبل و بعد)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `Basket` کامل است (فایل چک‌لیست).
- [ ] `BasketService` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-basket` صفر خطا؛ آزمون استقلال پاس؛ `service-migration.validate` پاس.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک، commit(های) ابزار در DotNetArch.

### Phase 10 - Adopt Notification
Status: In Progress (چرخهٔ ۱ Notification را با ابزار و فقط ساختاری به layout v3 ABP برد، 2.0.19، 85 tests، gate ‏22 پاس / 0 شکست با build و تست؛ HttpApi و کلاینت typed هنوز نیست (نوع‌هایی که بدون تغییر کد جابه‌جا نمی‌شوند). باز: تصمیم‌های مالک DA-D03/DA-K04، DA-M09، اثبات Docker، بررسی زندهٔ ۲۰)

Outcome:
- `corevia-notification` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (سرویس کوچک با ارائه‌دهنده‌های زیاد (SMS و push).)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-notification` و به‌روزرسانی آخرین شاخهٔ `corevia-notification`
- گزارش doctor (قبل و بعد)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `Notification` کامل است (فایل چک‌لیست).
- [ ] `NotificationService` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-notification` صفر خطا؛ آزمون استقلال پاس؛ `service-migration.validate` پاس.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک، commit(های) ابزار در DotNetArch.

### Phase 11 - Adopt OTP
Status: In Progress (چرخهٔ ۱ OTP را با ابزار و فقط ساختاری به layout v3 ABP برد، 2.0.16، 50 tests، gate ‏22 پاس / 0 شکست با build و تست؛ controller به HttpApi رفت. باز: تصمیم‌های مالک DA-D03/DA-K04، DA-M09، اثبات Docker، بررسی زندهٔ ۲۰)

Outcome:
- `corevia-otp` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (شکل استاندارد کوچک؛ سری را می‌بندد.)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-otp` و به‌روزرسانی آخرین شاخهٔ `corevia-otp`
- گزارش doctor (قبل و بعد)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `OTP` کامل است (فایل چک‌لیست).
- [ ] `OTPService` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-otp` صفر خطا؛ آزمون استقلال پاس؛ `service-migration.validate` پاس.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک، commit(های) ابزار در DotNetArch.

### Phase 11A - Adopt Sync
Status: In Progress (مخزن هرگز در مونوریپو نبود؛ شاخهٔ `migrate/abp-complete`، نسخهٔ 0.2.130، هنوز ادغام نشده. گذر سوم اعمال شد: کد مرده حذف شد (ایساکو، Bots، اعلان‌ها، product-changes)، آداپترها بر اساس سرویس همتا جدا شدند (‏`Infrastructure.CatalogService`، ‏`.OrderService`، ‏`.InvoiceService`، ‏`.Woo`، ‏`.Didar`)، state روی `Corevia.Kit.Cache` نسخه 1.2.0 (شاخهٔ `feature/cache-sync-primitives` در corevia-kit، منتظر انتشار)، Catalog روی کلاینت REST کیت؛ لایه‌های ABP یعنی Domain.Shared، Domain، Application، Infrastructure و Api؛ ۱۲۰ تست، build بدون هشدار، ‏`doctor` با ۰ خطا، kit-drift بدون یافته، gate: ‏۱۵ پاس / ۳ شکست / ۱ مدرک. باز: چک‌های ۱ و ۱۰ با ادغام و refresh گراف حل می‌شوند، چک ۱۴ (اثبات Docker) و چک ۲۰ (اثبات زنده) محیط مستقر می‌خواهند، ‏DA-D03/DA-K02 موکول شده. بدهی فنی در مخزن ثبت شده (‏`config-key-renames`، ‏`kit-adoption-debt`) و با فاز ۷ [رودمپ معماری پلاگین Sync](./corevia-sync-plugin-architecture-roadmap.fa.md) بسته می‌شود)

Outcome:
- `corevia-sync` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (یک worker یکپارچه‌سازی: بدون controller، بدون همتای MCP، بدون route گیت‌وی، تحویل به‌صورت سرویس ویندوز در کنار image داکر.)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-sync` و شاخهٔ `migrate/abp-complete`
- گزارش doctor (قبل و بعد)، اثبات حفظ منطق، سندهای تصمیم (بدون همتای MCP، بدون route گیت‌وی، حفظ منطق)، گزارش مالک، بهبودهای ابزار ادغام‌شده در DotNetArch (‏DA-A13 و اصلاح‌های انتقال لایه)

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [x] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [x] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `Sync` کامل است (فایل چک‌لیست).
- [ ] `CoreviaSync` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-sync` صفر خطا نشان می‌دهد؛ آزمون استقلال پاس است؛ `service-migration.validate` پاس می‌شود.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، `docs/evidence/dotnet-arch/logic-check.txt`، گزارش مالک، commit(های) ابزار در DotNetArch.

### Phase 11B - Adopt POS
Status: In Progress (مهاجرت فقط ساختاری روی شاخهٔ `migrate/abp-complete`، ادغام‌نشده؛ لایه‌های ABP با Api روی net48، ‏۴۰ تست، gate: ‏۱۱ پاس / ۴ شکست. باز: endpoint سلامت و discovery وجود ندارد (رفتار تازه)، تست dispatcher روی net9 ممکن نیست (میزبان تست net48 لازم است)، کلاینت typed به پشتیبانی Web API 2 در generator نیاز دارد، چک‌های ۱ و ۱۰ پس از ادغام، قرارداد چک ۱۵ برای میزبان ویندوز)

Outcome:
- `corevia-pos` کاملاً تحت کنترل DotNetArch است و کل چک‌لیست کامل شده است. (میزبان سرویس ویندوز روی .NET Framework 4.8 با بسته‌های Kit.Pos.)

Deliverables:
- پوشهٔ `.net-arch/` در `corevia-pos` و شاخهٔ `migrate/abp-complete`
- گزارش doctor (قبل و بعد)، اثبات حفظ منطق، گزارش مالک

Tasks:
- [x] آماده‌سازی: آخرین شاخهٔ ابزار و آخرین شاخهٔ سرویس را به‌روز کن، درخت تمیز را الزامی کن و نتیجهٔ build و تست پایه را ثبت کن.
- [x] کشف: `dotnet-arch doctor --json` را اجرا کن و گزارش و فهرست شکاف‌ها را به‌عنوان evidence ذخیره کن.
- [x] جذب: پوشهٔ `.net-arch/` را از روی سرویس بساز (state، قواعد، lock، ارجاع پروفایل) بدون تغییر هیچ فایل سورس؛ آزمون استقلال را بگذران (حذف `.net-arch/` و پاس‌شدن build و تست).
- [ ] اصلاح: اصلاحات تخلف از استاندارد در چک‌لیست را اعمال کن (ساختار، بهداشت build، کانتینر، پیکربندی، مستندات، تست)؛ کد کسب‌وکار فقط با استثنای تأییدشده یا تست پوششی.
- [ ] راستی‌آزمایی: build و تست برابر یا بهتر از پایه؛ `service-migration.validate` و اثبات build داکر پاس شود؛ تست‌های حفظ لاجیک در صورت لزوم پاس شود.
- [ ] گزارش: تغییرات و درس‌ها را به مالک گزارش کن، هر شکاف ابزار را به DotNetArch برگردان (ویژگی + تست + مستند)، چک‌لیست را اصلاح و به سرویس‌های قبلی back-fill کن، شاخه‌ها را هم‌گام کن.

Acceptance:
- [ ] آیتم‌های A تا F چک‌لیست برای `POS` کامل است (فایل چک‌لیست).
- [ ] `Corevia.Pos` حداقل به‌خوبی وضعیت پایه build و تست می‌شود.

Verification:
- `dotnet-arch doctor --json corevia-pos` صفر خطا نشان می‌دهد؛ آزمون استقلال پاس است؛ `service-migration.validate` پاس می‌شود.

Evidence:
- گزارش‌های doctor، خروجی build/test پایه و نهایی، گزارش مالک.

### Phase 12 - Sweep, Layout Decision and Close
Status: Planned

Outcome:
- همهٔ سرویس‌های .NET نسخهٔ نهایی چک‌لیست را پاس می‌کنند و سری بسته می‌شود.

Deliverables:
- گزارش جاروی نهایی doctor برای همهٔ سرویس‌ها؛ تصمیم جابه‌جایی ساختار پوشه برای هر سرویس؛ گزارش پایانی

Tasks:
- [ ] چک‌لیست فعلی روی هر یازده سرویس دوباره اجرا شود و هر شکاف back-fill شود.
- [ ] تأیید شود هر سرویس روی layout v3 با پروژه‌های لایه است (DEC-N012، DEC-N013) و هر شکاف بسته شود.
- [ ] کاتالوگ وضعیت، گراف (در صورت فعال‌بودن) و اثبات‌های داکر برای commitهای نهایی تازه شود.
- [ ] انتشار DotNetArch شامل ویژگی‌های انباشته (دروازهٔ جدا).
- [ ] backlog برنامه‌های آتی (تکمیل docs/swagger، ماژول CI، ماژول graphify، ماژول استقرار) به‌صورت رودمپ‌های جدید ثبت شود.

Acceptance:
- [ ] هر یازده فاز سرویس Complete است و جاروی تازهٔ doctor صفر خطا نشان می‌دهد.
- [ ] Definition of Done این رودمپ برقرار است.

Verification:
- جاروی doctor روی همهٔ سرویس‌ها؛ اجرای validatorها؛ آزمون استقلال روی هر سرویس.

Evidence:
- گزارش جارو، گزارش پایانی، release notes.

## Validation
- `roadmap.create-or-update` values pass.
- `roadmap-phase.execute` values produce a plan.
- Human-readable files have English/Persian pairs.
- No raw secrets exist in roadmap, checklist or decisions.

## Update Policy
Allowed:
- آیتم چک‌لیست اضافه یا کم شود (فاز بعدی لیست جدید را اجرا می‌کند؛ سرویس‌های قبلی back-fill می‌شوند).
- Status، لینک evidence و ترتیب سرویس‌ها با ثبت دلیل به‌روز شود.

Requires decision:
- افزودن هر چیز مخصوص Corevia به DotNetArch.
- اجازه‌دادن به ابزار برای تغییر کد کسب‌وکار.
- معافیت یک سرویس از layout ABP یا الزام پروژه‌های لایه (استثنای ثبت‌شده با دلیل لازم است).
- انتشار نسخهٔ DotNetArch.

## Metadata
- Last Updated: 2026-10-10
- Status: Draft
- Version: 0.2.0

## Change Log
- 2026-10-09: رودمپ مهاجرت به DotNetArch ساخته شد (فاز زیرساخت، یک فاز برای هر سرویس، جاروی نهایی).
- 2026-10-09: فاز ۰ (زیرساخت) در DotNetArch کامل شد؛ فاز ۱ (Catalog) شروع شد: جذب، doctor قبل/بعد، شاخه‌ها هم‌گام.
- 2026-10-09: فاز ۱ (Catalog) زیر DotNetArch به layout v2 مهاجرت کرد؛ gate ‏۲۲ از ۲۳ با فقط بررسی زنده باز؛ موارد باقی‌مانده ثبت شد.
- 2026-10-09: تصمیم‌های هم‌ترازی با ABP (DEC-N011..N014) ثبت شد (layout v3 با `src/` `test/` `etc/`، پروژه‌های لایه، اعلان مسیر در خود سرویس)؛ فاز جدید ۰A کار ابزار و پروفایل را نگه می‌دارد؛ فاز ۱ (Catalog) برای مهاجرت دوباره باز شد.
- 2026-10-09: فاز ۰A کامل شد و Catalog به layout v3 به سبک ABP مهاجرت دوباره کرد (corevia-catalog 1.3.4؛ gate ‏۲۲ از ۲۳ با فقط بررسی زنده باز).
- 2026-10-10: فازهای ۲ تا ۱۱ برای وظایف انجام‌شده تیک خوردند (راستی‌آزمایی تا وجود اثبات Docker و چک زنده باز می‌ماند)؛ فازهای 11A (Sync) و 11B (POS) اضافه شد؛ Sync روی `migrate/abp-complete` مهاجرت کرد (درخت کامل ABP، ۱۳۹ تست، gate: ‏۱۵ پاس / ۳ شکست / ۱ مدرک).

## Ownership
Product Engineering
