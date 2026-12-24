[English](./RUNTIME_MIGRATION_CHECKLIST_TEMPLATE.md) | [فارسی](./RUNTIME_MIGRATION_CHECKLIST_TEMPLATE.fa.md)

# چک‌لیست جامع مهاجرت و یکپارچه‌سازی Runtime Config/Secret/Discovery برای هر سرویس

این چک‌لیست برای هر سرویس (غیر از اینفراستراکچر) باید گام‌به‌گام اجرا و تیک شود. هر مورد را برای هر سرویس به صورت جداگانه ثبت و مستندسازی کنید.

---

## ۱. پاک‌سازی و طبقه‌بندی
- [ ] بررسی کامل appsettings.json، .env، docker-compose.yml، Program.cs و کلاس‌های options
- [ ] حذف کلیدهای بلااستفاده، تکراری و مرده
- [ ] طبقه‌بندی هر مقدار runtime به:
  - [ ] config غیرحساس -> Consul (ConfigCenterExtension)
  - [ ] secret -> Vault (SecretStoreExtension)
  - [ ] متادیتای discovery -> Consul discovery (ServiceDiscoveryExtension)

## ۲. انتقال و استانداردسازی
- [ ] همه configهای غیرحساس فقط در Consul (ConfigCenter)
- [ ] هیچ base-url در appsettings.json (یا Vault/Consul) نباشد؛ فقط env و آن هم صرفاً fallback
- [ ] همه base-urlها فقط از ServiceDiscoveryExtension خوانده شود
- [ ] همه configهای غیرحساس فقط از Consul (ConfigLoaderExtension)
- [ ] همه secretها فقط از Vault (SecretStoreExtension)
- [ ] همه ارتباطات بین سرویس‌ها فقط با base-urlهای resolve شده از discovery
- [ ] هیچ مقدار اضافی یا اشتباه (مثلاً base-url یا secret اشتباه) در Consul/Vault نباشد؛ اگر هست، حذف یا به محل درست منتقل شود (base-url فقط در discovery، نه config/secret)

## ۳. ثبت و صحت‌سنجی discovery
- [ ] ثبت سرویس در Consul discovery (health endpoint فعال)
- [ ] `ServiceID` فقط با الگوی canonical ثبت شود: `<company>-<env>-<project>-<service>-<port>`
- [ ] `CheckID` فقط فرم مشتق‌شده Consul باشد: `service:<ServiceID>`
- [ ] `Check.Name` برای health check فقط الگوی `<service-name>-health` داشته باشد
- [ ] هیچ registration تکراری برای همان `ServiceName` باقی نماند (رکوردهای non-canonical حذف شوند)
- [ ] تنظیمات ServiceDiscovery:Services برای هر dependency در Consul
- [ ] عدم وجود base-url مستقیم در Vault یا Consul (مگر برای discovery استاندارد)

## ۴. کد و اکستنشن
- [ ] استفاده فقط از اکستنشن‌های استاندارد (ConfigLoaderExtension، SecretStoreExtension، ServiceDiscoveryExtension)
- [ ] حذف همه helperها و resolve دستی
- [ ] همه DIها و کلاینت‌ها فقط از ResolveBaseUrlOrThrow
- [ ] مصرف‌کننده‌ها فقط از IConfiguration استفاده کنند (نه env/file مستقیم)
- [ ] ارتباطات قطع نشود و یکپارچگی کد حفظ شود

## ۵. fallback و fail-fast
- [ ] اگر Consul/Vault نبود، فقط از env/appsettings پیش‌فرض (bootstrap)
- [ ] هر خطا باید لاگ و exception واضح داشته باشد (بدون silent failure)
- [ ] پیام خطا dependency و serviceName را شفاف اعلام کند

## ۶. پاک‌سازی نهایی
- [ ] appsettings.json و .env فقط bootstrap و local defaults
- [ ] هیچ base-url یا config غیر bootstrap باقی نماند

## ۷. مستندسازی و spec-driven
- [ ] ثبت همه تغییرات در changelog و spec EN/FA
- [ ] تکمیل مستندسازی با templateهای docs/specs/_templates/runtime-migration-*
- [ ] تکمیل و validate چک‌لیست docs/RUNTIME_MIGRATION_CHECKLIST.md

## ۸. سینک و کنترل CI/CD
- [ ] Consul/Vault/Discovery همیشه با config/secret/discovery هر سرویس سینک
- [ ] اگر ورژن یا داکیومنتیشن یا سینک انجام نشده بود، pipeline قبل از build متوقف شود (pre-build)
- [ ] همه پیش‌نیازها و باگ‌ها قبل از merge رفع و چک شوند

## ۹. تست و اعتبارسنجی
- [ ] اجرای حداقل یک smoke test واقعی روی endpoint وابسته به config/secret
- [ ] ثبت شواهد عینی (Consul read، Vault read، health passing)
- [ ] ثبت شواهد عینی `ServiceID` و `CheckID` canonical در Consul

---

> این فایل را برای هر سرویس جداگانه کپی و تکمیل کنید. هر مورد باید با شواهد و مستندات تیک شود. پس از تکمیل و تأیید، commit و push انجام شود.
