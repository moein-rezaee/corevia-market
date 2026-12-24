[English](./roadmap.md)

# نقطه ورود Roadmapهای مارکت

## Endpoint / Definition of Done
- agent و CI بتوانند roadmap canonical مارکت را از مسیر استاندارد `docs/roadmaps/roadmap.md` کشف کنند.
- roadmapهای جزئی به جای کپی استاندارد، به `corevia-standards` و decision logهای خودشان لینک بدهند.

## Roadmap Links
- Parent: none
- Previous: none
- Next: [Market Payment/Profile Delivery Roadmap](./services/market-payment-profile-delivery-roadmap.fa.md)
- Depends On: [Corevia Standards](http://gitlab.example.invalid/corevia/standards/-/blob/develop/README.fa.md)
- Updates: roadmap discovery

## Purpose
این فایل entrypoint نازک برای validator استاندارد است. جزئیات اجرای پرداخت، پروفایل و ثبت‌نام در roadmap فرعی نگهداری می‌شود.

**نکته:** سورس اپلیکیشن Payment و مستندات سطح‌سرویسش به ریپوی مستقل [`corevia-payment`](https://gitlab.example.invalid/corevia/payment) منتقل شده (طبق DEC-018، [decision log](../decisions/payment-service-repo-migration-decision-log.fa.md)). `corevia-market` همچنان نمونهٔ خودش (نیک‌پلاس) از این سرویس را deploy و اجرا می‌کند — دیتابیس، config و namespace مستقل Consul/Vault خودش دست‌نخورده است — اما CI الان به‌جای build از سورس محلی، ایمیج از‌پیش‌ساخته را از `corevia-payment` pull می‌کند. فقط config زمان-دیپلوی (`PaymentService/{.env,appsettings.json,docker-compose.yml,ocelot.payment.json}`) در همین ریپو باقی مانده.

## Scope
- لینک به roadmapهای فعال مارکت.
- حفظ مسیر استاندارد discovery.

## Prerequisites
- `corevia-standards` در workspace کنار `corevia-market` در دسترس باشد.
- roadmapهای فرعی باید قبل از اجرا با `roadmap-phase.execute` plan شوند.

## Configuration
- metadata استاندارد در `.corevia/` نگهداری می‌شود.
- این entrypoint فقط لینک و discovery نگه می‌دارد و ruleهای مشترک را کپی نمی‌کند.

## Run / Usage
- برای پرداخت، پروفایل و ثبت‌نام سریع: [market-payment-profile-roadmap.fa.md](./market-payment-profile-roadmap.fa.md)
- برای MR، merge، deploy تست و تحویل پرداخت/پروفایل: [market-payment-profile-delivery-roadmap.fa.md](./services/market-payment-profile-delivery-roadmap.fa.md)
- برای اصلاح تمیز ارتباطات، ApiExposer و repo split: [market-module-first-communication-roadmap.fa.md](./services/market-module-first-communication-roadmap.fa.md)
- برای Adapter sibling مربوط به MCP در Identity، قرارداد امنیتی و rollout Local/Server: [identity-service-mcp-roadmap.fa.md](./services/identity-service-mcp-roadmap.fa.md)
- برای هماهنگی کلی پلتفرم پرداخت (قاعدهٔ کسب‌وکار + ریپو/زیرساخت/پرووایدر IranTarakonesh): [payment-platform-roadmap.fa.md](./payment-platform-roadmap.fa.md)
- برای جداسازی کامل مونوریپو به ریپوهای مستقل و آماده‌ی چندمستأجری: [market-decomposition-master-roadmap.fa.md](./services/market-decomposition-master-roadmap.fa.md)، ردیابی‌شده در [market-decomposition-status-catalog.fa.md](./services/market-decomposition-status-catalog.fa.md)
- برای decisionهای پرداخت: [market-payment-profile-decision-log.fa.md](../decisions/market-payment-profile-decision-log.fa.md)
- برای قراردادن همهٔ سرویس‌های .NET تحت کنترل DotNetArch، یک فاز برای هر سرویس با چک‌لیست قابل‌تنظیم: [dotnet-arch-adoption-roadmap.fa.md](./services/dotnet-arch-adoption-roadmap.fa.md)، چک‌لیست: [dotnet-arch-adoption-checklist.yaml](./services/dotnet-arch-adoption-checklist.yaml)
- معماری پلاگین ایده‌آل Sync (هستهٔ کمینه، آداپترها به‌صورت پلاگین کیت، بستن بدهی فنی، چندمستاجری به‌عنوان فصل جدا): [corevia-sync-plugin-architecture-roadmap.fa.md](./services/corevia-sync-plugin-architecture-roadmap.fa.md)، چک‌لیست: [corevia-sync-plugin-architecture-checklist.yaml](./services/corevia-sync-plugin-architecture-checklist.yaml)
- بدهی فنی باقی‌مانده از مهاجرت سرویس‌ها، همهٔ سرویس‌ها: [migration-technical-debt-register.fa.md](./services/migration-technical-debt-register.fa.md)
- برای حادثه جاری نیک‌پلاس/سپیدار (کرش‌لوپ CatalogService/InvoiceService و 401 سپیدار‌گیت‌وی): [nikplus-sepidar-integration-incident-roadmap.fa.md](./services/nikplus-sepidar-integration-incident-roadmap.fa.md)

## Validation / Verification
- `ruby ../corevia-standards/validators/corevia-standards/validate.rb --target . --check-repo`

## Troubleshooting
- اگر roadmap فرعی در discovery دیده نمی‌شود، لینک آن را در بخش Run / Usage همین فایل و جفت فارسی/انگلیسی بررسی کنید.
- اگر validator لینک محلی را رد کرد، مسیر را نسبت به همین پوشه اصلاح کنید.

## Change Log
- 2026-09-17: افزودن roadmap حادثه نیک‌پلاس/سپیدار (srv-nikplus-155).
- 2026-09-16: افزودن یادداشتی که سورس اپلیکیشن Payment به ریپوی مستقل `corevia-payment` منتقل شده (DEC-018)؛ این ریپو فقط config زمان-دیپلوی خودش برای این سرویس را نگه می‌دارد.
- 2026-06-16: ایجاد entrypoint استاندارد roadmap.
- 2026-06-16: افزودن لینک roadmap ماژول‌فرست ارتباطات.
- 2026-06-18: افزودن لینک roadmap تحویل MR/test/deploy پرداخت و پروفایل.
- 2026-08-13: افزودن roadmap Adapter sibling MCP در IdentityService و مرز Decisionهای امنیتی آن.
- 1405/06/23: افزودن لینک roadmap مادر پلتفرم پرداخت (`payment-platform-roadmap.fa.md`) که رودمپ قاعدهٔ کسب‌وکار پرداخت و رودمپ مهاجرت ریپوی PaymentService/پرووایدر IranTarakonesh را هماهنگ می‌کند.
- 2026-09-21: افزودن لینک رودمپ مادر جداسازی Market و کاتالوگ وضعیت آن.

## Ownership
Product Engineering
