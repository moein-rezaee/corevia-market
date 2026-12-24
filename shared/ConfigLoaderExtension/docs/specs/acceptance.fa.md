[English](./acceptance.md)

# مشخصات پذیرش ConfigLoaderExtension

## سناریو 1: ادغام کانفیگ
- Given کلیدهای کانفیگ متمرکز زیر prefix تنظیم‌شده وجود داشته باشند
- When اکستنشن bootstrap اجرا شود
- Then کلیدهای بخش‌بندی‌شده .NET در IConfiguration در دسترس باشند

## سناریو 1C: اجباری بودن مسیرهای bootstrap
- Given مقدار `CONFIG_CENTER_PREFIX` یا `SECRET_STORE_PATH` وجود نداشته باشد یا خالی باشد
- When اکستنشن bootstrap اجرا شود
- Then startup با پیام خطای روشن و بدون افشای secret، کلید bootstrap مفقود را اعلام کند

## سناریو 1D: Prefix اختصاصی سرویس در Consul
- Given مقدار `CONFIG_CENTER_PREFIX` به prefix اختصاصی سرویس در Consul اشاره کند
- When اکستنشن bootstrap کانفیگ متمرکز را می‌خواند
- Then ConfigCenter با همان prefix query شود
- And کلیدهای برگشتی بدون نیاز به مسیر سخت‌کدشده سرویس، relative به همان prefix نگاشت شوند

## سناریو 1A: load شدن env در سرویس native
- وقتی سرویس native نصب‌شده با working directory متفاوت از مسیر برنامه منتشرشده اجرا می‌شود
- و working directory فایل `.env` دارد اما `SECRET_STORE_PATH` را تعریف نکرده است
- و فایل `.env` کنار executable منتشرشده وجود دارد
- زمانی که `RuntimeEnvironmentFileLoader.Load()` قبل از ساخت `WebApplicationBuilder` اجرا شود
- آنگاه کلیدهای bootstrap مثل `VAULT_ADDR`، `VAULT_TOKEN` و `SECRET_STORE_PATH` در `IConfiguration` قابل دسترسی هستند
- و سکرت‌های Vault مثل `JWT_SECRET` قبل از registration مربوط به JWT merge می‌شوند

## سناریو 1B: وجود فایل env در خروجی publish
- وقتی پروژه API فایل `.env` محلی سرویس دارد
- و پروژه برای پکیج native publish می‌شود
- آنگاه خروجی publish فایل `.env` را کنار executable دارد
- و سرویس نصب‌شده بدون وابستگی به working directory سرویس manager، مقادیر bootstrap Vault را load می‌کند

## سناریو 2: نگاشت Kebab-Case
- Given مسیر نسبی کلید Consul مانند `notification-sms/templates/otp` باشد
- When نگاشت کلیدها انجام شود
- Then کلید `NotificationSms:Templates:Otp` در IConfiguration موجود باشد

## سناریو 3: ادغام سکرت
- Given مسیر معتبر سکرت در Vault وجود داشته باشد
- And فایل `.env` محلی برای همان کلید placeholder خالی داشته باشد
- When اکستنشن bootstrap اجرا شود
- Then کلیدهای سکرت سبک env در IConfiguration در دسترس باشند
- And placeholder خالی محلی مقدار secret متمرکز را override نکند

## سناریو 3B: اولویت مقدار متمرکز
- Given کلید `ORDER_BASE_URL` هم در مسیر Vault سرویس و هم در `.env` سازگاری محلی وجود داشته باشد
- When خواندن Vault موفق باشد
- Then مقدار Vault مقدار نهایی `IConfiguration["ORDER_BASE_URL"]` باشد
- And مقدار local فقط وقتی استفاده شود که کلید متمرکز قابل خواندن نباشد

## سناریو 4: حالت fallback
- Given Consul/Vault در دسترس نباشد
- When اکستنشن bootstrap اجرا شود
- Then مقادیر محلی appsettings/environment همچنان قابل استفاده بماند
- And لاگ هشدار/خطا فعال شدن fallback را بدون افشای secret ثبت کند

## سناریو 5: اجرای مستقل بدون bootstrap مرکزی
- Given `CONFIG_CENTER_PREFIX` یا `SECRET_STORE_PATH` برای اجرای مستقل omit شده باشد
- When اکستنشن bootstrap اجرا شود
- Then مسیر provider مربوطه skip شود
- And هیچ prefix یا مسیر secret پیش‌فرض متعلق به سرویس دیگر استفاده نشود

## سناریو 4A: بازیابی با cache provider
- وقتی installer یک snapshot کامل در `COREVIA_RUNTIME_CACHE_PATH` seed کرده باشد
- زمانی که Consul یا Vault هنگام startup در دسترس نباشد
- آنگاه آخرین snapshot محلی مقدارهای متمرکز مفقود را تامین کند
- و خواندن ناقص یا شکست‌خورده provider snapshot را overwrite نکند

## سناریو 4B: refresh پنج‌دقیقه‌ای
- وقتی هر دو provider بعد از startup دوباره قابل دسترسی شوند
- زمانی که بازه refresh hosted سپری شود
- آنگاه snapshot کامل محلی به‌صورت atomic با مقدارهای فعلی Consul و Vault جایگزین شود
- و شکست refresh snapshot قبلی را حفظ کند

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
