# OnlineShop — مونو‌ریپوی میکروسرویس‌ها (DotNet 9)

[English](./README.md) | [فارسی](./README.fa.md)

## Purpose

این فایل مرجع اصلی برای معرفی پروژه، اجزای اصلی، و مسیر ورود به مستندات است.

- پاسخ صفحه‌بندی‌شدهٔ CatalogService هنگام cache سرد، تصاویر موجود MinIO را resolve می‌کند تا کارت‌های فروشگاه با جزئیات محصول هم‌راستا بمانند.
- OrderService کد صریح `ProductCode` را پیش از ایجاد مشتری/پیش‌فاکتور از Catalog verify می‌کند تا SKU خام resolve‌نشده به رفرنس قلم سپیدار نرسد.

## Scope

- معرفی ساختار کلی پروژه
- مسیر اجرای توسعه محلی
- لینک به استانداردهای مستندسازی و ایندکس اسناد

## Prerequisites

- `.NET SDK 9`
- `Docker` و `Docker Compose`
- دسترسی به فایل‌های محیطی اصلی سرویس‌ها

## Configuration

- کانفیگ‌های هر سرویس در مسیر همان سرویس نگهداری می‌شود.
- کلیدهای حساس فقط از طریق محیط (env) تامین می‌شوند.
- برای جزئیات کامل قواعد کانفیگ به `docs/AGENTS.md` مراجعه کنید.

## Run

- بیلد کل راه‌حل: `dotnet build Corevia.sln`
- اجرای یک سرویس: ورود به `<Service>/<Service>.Api` و اجرای `dotnet run`
- اجرای imageهای از قبل ساخته‌شده با `docker compose up` مطابق مستند سرویس/زیرساخت
- برای build محلی و احراز‌شده با Compose، credential را فقط در runtime تنظیم و secret موقت NuGet را بسازید:
  ```bash
  export NEXUS_USER='<NEXUS_USER>'
  export NEXUS_PASSWORD='<NEXUS_PASSWORD>'
  export NUGET_CONFIG="$(sh .ci/create-nuget-config.sh)"
  docker compose up --build
  ```

## Shared Extensions

## Adapterهای سرویس MCP

`IdentityService` اولین سرویس Market با Sibling اجرایی MCP مطابق استاندارد Corevia است. Runtime، Allowlist چهار Tool، قواعد امنیتی، Transportها و شواهد آن در [راهنمای IdentityService MCP](IdentityService/README.fa.md) و [شواهد پیاده‌سازی Runtime](IdentityService/docs/specs/mcp-runtime-implementation-evidence.fa.md) ثبت شده‌اند. نصب Local از stdio/Loopback احراز‌شده و نصب روی سرور مشتری از HTTPS احراز‌شده یا شبکه خصوصی صریحاً مورد اعتماد استفاده می‌کند. Gateway مرکزی MCP زیرساخت اختیاری آینده است و Dependency فعلی نیست.

## Validation

- بررسی سلامت مستندات: `scripts/docs/audit.sh`
- بررسی ایندکس اسناد: `docs/INDEX.md` و `docs/INDEX.fa.md`

## مشارکت در پروژه

**قبل از اینکه کد commit کنید**، [CONTRIBUTING.fa.md](./CONTRIBUTING.fa.md) ([English](./CONTRIBUTING.md)) را مطالعه کنید برای:

- ✅ الزام اپدیت نسخه (version) هنگام تغییر کد
- ✅ الزامات اپدیت مستندات (جفت EN + FA)
- ✅ روش نصب pre-commit hooks
- ✅ workflow گیت و فرمت پیام commit
- ✅ مراحل تایید CI/CD که با آنها برخورد خواهید کرد

**شروع سریع**: `bash scripts/setup-git-hooks.sh` برای نصب تایید‌کننده‌های pre-commit.

## Runtime Config, Secrets, and Discovery Standard (Mandatory)

- کانفیگ غیرحساس متمرکز: Consul با `ConfigCenterExtension`.
- سکرت‌های متمرکز: Vault با `SecretStoreExtension`.
- ادغام bootstrap در startup سرویس: `ConfigLoaderExtension`.
- قرارداد startup: `AddConfigLoaderExtension(...)` باید قبل از bind شدن optionها اجرا شود.
- قرارداد نام‌گذاری: کلیدهای Consul به‌صورت slash-separated kebab-case ذخیره می‌شوند و در `IConfiguration` به کلیدهای PascalCase نگاشت می‌شوند.
- قرارداد service discovery: هر instance سرویس باید در Consul با health endpoint معتبر ثبت شود.

## Nexus Registry

- رجیستری خصوصی canonical داکر `nexus.example.invalid:8083` است.
- گروه خصوصی NuGet برابر `http://nexus.example.invalid:8081/repository/nuget-group/index.json` است.
- مسیرهای قدیمی `192.0.2.2:8082`، `198.51.100.155:8082` و `18882` بازنشسته‌اند و نباید استفاده شوند.
- برای build از `scripts/docker-build/build.sh` استفاده کنید و `NEXUS_USER` و `NEXUS_PASSWORD` را فقط در runtime تنظیم کنید. credential در `NuGet.config` ذخیره نمی‌شود و با BuildKit به‌صورت secret موقت مصرف می‌شود.

## Troubleshooting

- اگر بین نسخه فارسی/انگلیسی اختلاف وجود داشت، ابتدا فایل استاندارد را بررسی کنید:
  - `docs/standards/DOCUMENTATION_STANDARD.md`
  - `docs/standards/DOCUMENTATION_STANDARD.fa.md`
- اگر لینک‌ها شکسته بودند، `scripts/docs/audit.sh` را اجرا و خطاها را اصلاح کنید.

## Change Log

- 2026-10-02: OrderService ثبت ردیف واسط/درصد سهمِ قابل‌تنظیم برای پیش‌فاکتور Woo را با شناسهٔ `FMK.spGetNextId` و به‌صورت اتمیک کنار Quotation پشتیبانی می‌کند.
- 2026-10-12: OrderService کد کالای صریح upstream را پیش از persistence به BusinessId فعال سپیدار resolve می‌کند و از ثبت کد خام در `ItemRef` جلوگیری می‌کند.

- 2026-09-22: حذف کامل WooSyncService از این مونوریپو؛ این سرویس به‌عنوان provider ووکامرس به ریپوی `corevia-sync` منتقل شد و جایگزینی توی این مونوریپو برنامه‌ریزی نشده. DidarSyncService هم منسوخ‌شده (deprecated) علامت‌گذاری شد (جایگزین آن provider دیدار در `corevia-sync` است) و در یک پاک‌سازی بعدی از این مونوریپو حذف خواهد شد.
- 2026-09-21: حذف کامل RubikaBotService و `shared/RubikaBot` (فاز B1 [رودمپ مادر جداسازی Market](docs/roadmaps/services/market-decomposition-master-roadmap.fa.md))؛ هیچ جایگزینی توی این مونوریپو برنامه‌ریزی نشده.
- 2026-05-29: ایجاد سفارش در OrderService در نبود `CustomerId` با resolve/ایجاد مشتری بر اساس اطلاعات صورتحساب انجام می‌شود.
- 2026-05-29: CustomerService اجازه ایجاد مشتری حقیقی با توکن سرویس دارای scope `customer.write` را در `POST /v1/api/RealCustomer` داد.
- 2026-04-11: افزودن WooSyncService و انتقال مالکیت سینک ووکامرس از OrderService.
- 2026-02-17: بازنویسی کامل README فارسی بر اساس استاندارد مستندسازی.
- 2026-04-05: افزودن معرفی اکستنشن اشتراکی RubikaBot.
- 2026-04-05: افزودن معرفی RubikaBotService.
- 2026-08-28: مقصد canonical Nexus و الگوی امن restore خصوصی NuGet مستند شد.

## Ownership

- Owner: Platform Engineering

## Metadata

- Last Updated: 2026-05-29

- Last Updated: 2026-08-28
- Status: Active
- Version: 1.0.0

## Run / Usage

راهنمای اجرا و نحوه استفاده.

## Validation / Verification

فرآیند اعتبارسنجی و تصدیق.
