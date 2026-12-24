[English](./contracts.md) | [فارسی](./contracts.fa.md)

# مشخصات قراردادهای NotificationService

## پوش همراه پیامک
- درخواست `POST /v1/api/Notifications/Send` فیلد اختیاری `pushUserId` از نوع GUID دارد.
- بعد از ارسال موفق پیامک، قالب پوش متن را با همان پارامترها ساخته و به subscriptionهای فعال کاربر می‌فرستد.
- خطای provider پوش یا نبود subscription باعث شکست پیامک نمی‌شود.
- قالب‌های پرداخت: `206405` برای wallet و `180507` برای invoice.
- درخواست OTP می‌تواند `pushPhoneNumber` داشته باشد؛ فقط subscriptionای هدف قرار می‌گیرد که قبلاً با درخواست احراز‌شده به همان شماره متصل شده باشد.
- subscriptionها در مسیر پایدار `PUSH_SUBSCRIPTIONS_DB_PATH` ذخیره می‌شوند و volume پایدار لازم دارند.
- `PushSubscriptionsDbPath` یک کلید غیرحساس Consul با نام `push-subscriptions-db-path` است و appsettings default و fallback محیطی `PUSH_SUBSCRIPTIONS_DB_PATH` دارد.
- job دپلوی NotificationService پوشه writable `data` را ایجاد و روی `/data` mount می‌کند؛ provisioning کلید مرکزی Consul توسط workflow runtime-provider انجام می‌شود چون host دپلوی به alias داخلی Docker دسترسی ندارد.
- payload پوش OTP شامل `data.type=otp` و خود کد است تا صفحه لاگین باز بتواند بدون کلیک اعلان، autofill و verify کند.

## آدرس پایه API
- `http://<host>:5260/v1/api`

## حوزه های اصلی قرارداد
- ارسال پیامک
- ارسال پوش
- نگاشت وضعیت/خطا بر اساس پروایدر

## قرارداد وضعیت و خطا
- خطاهای اعتبارسنجی یا ورودی کسب و کاری: `400`
- احراز هویت/مجوز: `401/403`
- پیدا نشدن منبع: `404`
- تداخل کسب و کاری: `409`
- پیاده سازی نشده (صریح): `501`

## قاعده قرارداد داده
- قرارداد بیرونی نباید شناسه های داخلی یا وابسته به پروایدر را افشا کند.
- اسکیمای payload در Swagger باید با payload واقعی HTTP یکسان باشد.

## قرارداد پیکربندی زمان اجرا
- سرویس قبل از bind شدن optionها، `AddConfigLoaderExtension(builder)` را اجرا می کند تا مقادیر متمرکز در IConfiguration ادغام شوند.
- سرویس برای کانفیگ غیرحساس متمرکز، `AddConfigCenterExtension(builder.Configuration)` را ثبت می کند.
- سرویس برای انتزاع مدیریت سکرت، `AddSecretStoreExtension(builder.Configuration)` را ثبت می کند.
- مسیرهای kebab-case در Consul قبل از bind شدن به کلیدهای .NET تبدیل می شوند (`section-name/sub-key` -> `SectionName:SubKey`).
- bootstrap مربوط به push با `AddPushNotificationExtensionWithValidation(builder.Configuration)` اعتبارسنجی می شود.
- کلیدهای سکرت ضروری برای push شامل `VAPID_SUBJECT`، `VAPID_PUBLIC_KEY` و `VAPID_PRIVATE_KEY` هستند و اگر بعد از merge کانفیگ ها موجود نباشند، startup باید با exception شفاف متوقف شود.
- فایل های local فقط مقادیر bootstrap مربوط به خود سرویس را نگه می دارند (`ASPNETCORE_ENVIRONMENT`، `NOTIFICATION_APP_VERSION`، آدرس/توکن providerها و prefix/path اختصاصی Consul/Vault).
- `NotificationService.Api/appsettings.json` باید همیشه JSON معتبر و غیرخالی بماند و defaultهای غیرحساس لازم برای startup (`Jwt`، `Swagger`، پیش‌فرض‌های SMS/template و تنظیمات پایه push) را نگه دارد.
- این تغییر فقط سیم کشی داخلی زمان اجرا است و قرارداد API بیرونی را تغییر نمی دهد.

## آخرین به روزرسانی
- 2026-04-22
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
