[English](./README.md)

# ConfigLoaderExtension (فارسی)

Metadata:
- Last Updated: 2026-08-05
- Owner: Platform Engineering
- Status: Active
- Version: 1.1.6

- Last Updated: 2026-08-28
- Owner: Platform Engineering
- Status: Active
- Version: 1.1.3

## Purpose
ارائه یک اکستنشن shared برای bootstrap پیکربندی متمرکز تا مقادیر Consul و Vault قبل از bind شدن optionها وارد `IConfiguration` شوند.

## Scope
- merge مقادیر کانفیگ متمرکز به کلیدهای استاندارد `.NET`.
- merge مقادیر سکرت به کلیدهای سبک env برای سازگاری با اکستنشن‌های موجود.
- load کردن فایل `.env` از working directory فعلی و سپس از مسیر executable منتشرشده برای نصب native سرویس‌ها، بدون override کردن مقادیر موجود در process یا working directory و بدون import کردن placeholderهای خالی.
- fallback امن به appsettings/env محلی در صورت در دسترس نبودن providerها.
- cache محلی service-scoped در `COREVIA_RUNTIME_CACHE_PATH` آخرین snapshot کامل Consul/Vault را برای restart و اختلال provider نگه می‌دارد.
- یک refresh hosted هر پنج دقیقه پس از برگشت دسترسی هر دو provider این snapshot را به‌روزرسانی می‌کند.

## Key Mapping Rule
- مسیر نسبی کلیدهای Consul با جداکننده `/` و قطعات kebab-case ذخیره می‌شود.
- `ConfigLoaderExtension` این مسیر را به کلیدهای `.NET` با فرم `Section:Nested:Key` تبدیل می‌کند.
- هر قطعه kebab-case به PascalCase تبدیل می‌شود و قطعات عددی بدون تغییر می‌مانند.
- مثال:
    - Consul key: `nikplus/online-shop/prd/notification-service/notification-sms/templates/otp`
    - Relative path: `notification-sms/templates/otp`
    - Final IConfiguration key: `NotificationSms:Templates:Otp`

## Prerequisites
- وابستگی پروژه به `ConfigCenterExtension` و `SecretStoreExtension` برقرار باشد.
- متغیرهای runtime برای دسترسی به providerها تنظیم شده باشد.

## Configuration
- `CONFIG_CENTER_PREFIX`: پیشوند مسیر Consul برای کانفیگ سرویس.
- `SECRET_STORE_PATH`: مسیر Vault برای سکرت‌های سرویس.
- هر دو مقدار کلید bootstrap اجباری هستند. `CONFIG_CENTER_PREFIX` به عنوان prefix کوئری Consul استفاده می‌شود و `SECRET_STORE_PATH` باید relative به mount تنظیم‌شده Vault باقی بماند.
- `COREVIA_RUNTIME_CACHE_PATH` مسیر فایل cache محلی هر سرویس است. installer قبل از start آن را seed می‌کند؛ bootstrap زمان اجرا هنگام قطعی Consul یا Vault از آخرین snapshot کامل استفاده می‌کند و پاسخ ناقص را جایگزین cache نمی‌کند.
- مقدارهای متمرکز که با موفقیت خوانده می‌شوند نسبت به مقدارهای compatibility محلی اولویت نهایی دارند. مقدارهای `.env`/environment فقط هنگام نبود کلید متمرکز fallback هستند.

## Run / Usage
```csharp
RuntimeEnvironmentFileLoader.Load();

builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.AddConfigLoaderExtension();
```

هم `WebApplicationBuilder` و هم `HostApplicationBuilder` عمومی پشتیبانی می‌شوند. Overload مربوط به Generic Host برای Transportهای Process مانند MCP `stdio` استفاده می‌شود تا Bootstrap کانفیگ به اجرای HTTP Server وابسته نباشد.

## Validation / Verification
- سرویس build شود و bind شدن optionها بررسی شود.
- override شدن مقادیر متمرکز نسبت به appsettings محلی تایید شود.
- fallback هنگام قطع بودن Consul/Vault تایید شود.
- هنگام قطع بودن هر دو provider، استفاده از cache seed شده در restart و سپس تغییر timestamp cache بعد از بازگشت providerها و گذشت بازه پنج دقیقه بررسی شود.

## Troubleshooting
- اگر مقدار متمرکز اعمال نشد، `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH` را چک کنید.
- اگر bootstrap قبل از دسترسی به provider شکست خورد، وجود مقدار غیرخالی `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH` را در `.env` سرویس یا environment فرایند بررسی کنید.
- `CONSUL_HTTP_ADDR/CONSUL_HTTP_TOKEN` و `VAULT_ADDR/VAULT_TOKEN` را بررسی کنید.
- در نصب‌های launchd/systemd/Windows Service، وقتی working directory سرویس مسیر برنامه نیست، فایل `.env` سرویس باید کنار executable منتشرشده قرار داشته باشد.
- پروژه‌های API فایل `.env` سرویس را از طریق `Directory.Build.targets` ریشه وارد خروجی publish می‌کنند؛ اگر پکیج native مقادیر bootstrap Vault را ندارد، ابتدا وجود `.env` در مسیر نصب برنامه را بررسی کنید.

## Change Log
- 2026-08-05: نسخه 1.1.6 با cache اتمیک service-scoped برای Consul/Vault، fallback در startup به آخرین snapshot کامل و refresh پس‌زمینه پنج‌دقیقه‌ای اضافه شد.
- 2026-06-16: نسخه 1.1.4 load شدن `.env` در پکیج native را additive کرد تا حتی وقتی working directory سرویس manager فایل `.env` دیگری دارد، فایل کنار executable بتواند مسیرهای bootstrap مفقود را تامین کند؛ placeholderهای خالی `.env` دیگر وارد environment فرایند نمی‌شوند تا secretهای متمرکز را override نکنند؛ همچنین target ریشه publish برای کپی تضمینی `.env` سرویس‌ها به خروجی publish اضافه شد.
- 2026-06-18: نسخه 1.1.5 مقدارهای موفق Consul/Vault را لایه نهایی configuration کرد تا URLهای compatibility داخل پکیج نتوانند مقدار runtime متمرکز را override کنند.
- 2026-06-16: نسخه 1.1.3 هندلینگ service-scoped مسیرهای bootstrap را بازگرداند؛ `CONFIG_CENTER_PREFIX`/`SECRET_STORE_PATH` اجباری شدند، Consul از prefix تنظیم‌شده خوانده می‌شود و fallback سخت‌کدشده مسیر سرویس حذف شد.
- 2026-06-13: نسخه 1.1.2 با افزودن `RuntimeEnvironmentFileLoader` تا نصب native سرویس‌ها بتواند `.env` را از مسیر executable منتشرشده بخواند.

- 2026-08-28: نسخه 1.1.3 با افزودن Overload مربوط به Generic Host برای Transportهای بدون HTTP مانند MCP `stdio` منتشر شد و ترتیب و رفتار Merge قبلی حفظ شد.
- 2026-06-19: نسخه 1.1.2 در نبود `CONFIG_CENTER_PREFIX` یا `SECRET_STORE_PATH` bootstrap مرکزی را skip می‌کند تا fallback مستقل appsettings/env حفظ شود و مسیر پیش‌فرض سرویس دیگر وارد نشود.
- 2026-04-09: نسخه 1.1.1 لاگ هشدار صریح برای فعال شدن fallback در Consul/Vault اضافه کرد.
- 2026-04-08: نسخه 1.1.0 با افزودن abstractionهای `IConfigurationBootstrapService` و `IConfigurationKeyMapper` و انتقال orchestration به `Core/ConfigLoaderService`.
- 2026-04-08: نسخه 1.0.0 انتشار اولیه.

## Ownership
- Owner: Platform Engineering
