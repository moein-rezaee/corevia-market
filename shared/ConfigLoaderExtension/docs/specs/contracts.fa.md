[English](./contracts.md)

# مشخصات Contracts برای ConfigLoaderExtension

## قرارداد عمومی
- `AddConfigLoaderExtension(WebApplicationBuilder)`
- `RuntimeEnvironmentFileLoader.Load()`

## قرارداد Abstraction
- `IConfigurationBootstrapService` مسئول orchestration ادغام مقادیر متمرکز است.
- `IConfigurationKeyMapper` مسئول نگاشت کلیدهای مسیر به کلیدهای IConfiguration در .NET است.
- `DependencyInjection` فقط wiring سرویس‌ها و اجرای bootstrap را انجام می‌دهد.

## قرارداد رفتاری
- متد `RuntimeEnvironmentFileLoader.Load()` ابتدا فایل `.env` را از `Directory.GetCurrentDirectory()` load می‌کند.
- اگر مسیر متفاوت باشد، فایل `.env` از `AppContext.BaseDirectory` هم load می‌شود تا مقادیر bootstrap کنار executable در پکیج native بتوانند کلیدهایی را که working directory تامین نکرده پر کنند.
- مقادیر env موجود در process نسبت به مقادیر فایل `.env` اولویت دارند.
- مقدارهای خالی `.env` نادیده گرفته می‌شوند و نباید وارد environment فرایند شوند، تا placeholderهای محلی مثل `SQLSERVER_PASSWORD=` بعد از merge شدن bootstrap، secretهای متمرکز را override نکنند.
- مقدارهایی که با موفقیت از Consul و Vault خوانده می‌شوند لایه نهایی configuration هستند و مقدارهای compatibility غیر-bootstrap در `.env` یا process environment را override می‌کنند.
- مقدار local فقط وقتی fallback صریح است که provider مرکزی fail شود یا کلید متناظر را برنگرداند.
- خروجی publish پروژه‌های API باید فایل `.env` محلی سرویس را شامل شود تا پکیج‌های native مقادیر bootstrap را کنار executable نصب کنند.
- این رفتار اجرای local را حفظ می‌کند و همزمان نصب‌های launchd/systemd/Windows Service را که working directory متفاوت دارند پوشش می‌دهد.
- با `CONFIG_CENTER_PREFIX` کلیدهای کانفیگ مرتبط را انتخاب می‌کند.
- با `SECRET_STORE_PATH` (مسیر relative نسبت به mount تنظیم‌شده در SecretStore) سکرت‌های زمان اجرا را بارگذاری می‌کند.
- `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH` مقدارهای bootstrap اجباری هستند؛ اکستنشن نباید prefix/path سخت‌کدشده سرویس دیگری را جایگزین کند.
- ConfigCenter با `CONFIG_CENTER_PREFIX` تنظیم‌شده query می‌شود؛ کلیدهای absolute برگشتی قبل از نگاشت kebab-case به مسیر relative نسبت به همان prefix نرمال می‌شوند.
- مقادیر merge شده را با in-memory collection به IConfiguration اضافه می‌کند.
- در صورت در دسترس نبودن providerها یا omit عمدی prefix/path bootstrap، fallback حفظ می‌شود.
- وقتی هر یک از providerها در دسترس نباشد، آخرین snapshot کامل از `COREVIA_RUNTIME_CACHE_PATH` خوانده می‌شود؛ پاسخ ناقص provider نباید این snapshot را overwrite کند.
- یک refresh hosted هر پنج دقیقه تلاش می‌کند cache کامل Consul/Vault را جایگزین کند؛ شکست refresh snapshot قبلی را حفظ می‌کند.
- در حالت fallback باید لاگ هشدار/خطای قابل مشاهده تولید شود و هیچ secretی در لاگ فاش نشود.

## قرارداد سازگاری
- باید با APIهای `ConfigCenterExtension` و `SecretStoreExtension` سازگار بماند.
- نباید نیازمند تغییر در کد domain/application سرویس مصرف‌کننده باشد.

## آخرین به‌روزرسانی
- 2026-08-05

## Purpose

هدف اصلی و کاربرد این بخش یا ماژول.
## Scope

محدوده و بازه تاثیر این بخش.
## Prerequisites

پیش‌نیازهای لازم برای استفاده یا اجرای این بخش.
## Configuration

راهنمای تنظیمات و پیکربندی.
## Run / Usage

راهنمای اجرا و نحوه استفاده.
## Validation / Verification

فرآیند اعتبارسنجی و تصدیق.
## Troubleshooting

راهنمای حل مشکلات عام.
## Change Log

سابقه تغییرات و نسخه‌های این بخش.
## Ownership

مسئول و نگهداری.
