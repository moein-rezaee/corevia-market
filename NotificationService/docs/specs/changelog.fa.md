[English](./changelog.md) | [فارسی](./changelog.fa.md)

# تاریخچه تغییرات مشخصات NotificationService

## 0.5.6 (2026-07-11)
- ارسال Push مکمل برای OTP بر اساس شماره موبایل تأییدشده اضافه شد.
- ذخیره‌سازی پایدار subscriptionها با فایل اتمیک قابل تنظیم اضافه شد.

## 0.5.5 (2026-07-11)
- ارسال best-effort پوش بعد از پیامک موفق پرداخت با همان پارامترهای پیامک اضافه شد.
- قالب‌های پوش wallet و invoice بدون تغییر اکستنشن‌های Vault/Consul اضافه شدند.
- نسخه runtime به `2.0.13` افزایش یافت.

## 0.5.6 (2026-07-11)
- ذخیره‌سازی پایدار subscription و هدف‌گیری شماره تأییدشده برای Push مکمل OTP اضافه شد.
- نسخه runtime به `2.0.14` افزایش یافت.

## 0.5.4 (2026-06-30)
- mapping پیش‌فرض templateهای فراپیامک برای پیامک‌های بعد از پرداخت اضافه شد: `PaymentWalletReceiptRegistered` -> `206405` و `PaymentInvoiceRegistered` -> `180507`.
- ثبت شد که PaymentService در شارژ کیف پول فقط پیامک receipt و در خرید آنلاین فقط پیامک فاکتور ارسال می‌کند.
- نسخه NotificationService برای این تغییر قرارداد runtime پیامک با `2.0.12` همگام شد.

## 0.5.3 (2026-04-22)
- فایل baseline معتبر برای `NotificationService.Api/appsettings.json` برگردانده شد تا startup سرویس به خاطر خالی بودن فایل پیکربندی متوقف نشود.
- نسخه NotificationService برای این تغییر بازیابی runtime با `2.0.8` همگام شد.

## 0.5.2 (2026-04-13)
- اعتبارسنجی fail-fast برای bootstrap بخش push با `AddPushNotificationExtensionWithValidation(...)` اضافه شد تا نبودن سکرت های `VAPID_*` به جای failure در زمان request، startup را متوقف کند.
- مستندات چک لیست runtime migration برای NotificationService با شواهد audit و طبقه بندی محلی اضافه شد و وضعیت verify بیرونی Consul/Vault/discovery در نبود دسترسی runtime به صورت blocked ثبت شد.
- نسخه NotificationService برای این تغییر رفتاری زمان اجرا با `2.0.7` همگام شد.

## 0.5.0 (2026-04-08)
- اکستنشن bootstrap زمان اجرا اضافه شد تا مقادیر Consul و Vault قبل از bind شدن optionها وارد IConfiguration شوند.
- قرارداد زمان اجرا با مسیرهای `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH` شفاف شد.
- نام اکستنشن به `ConfigLoaderExtension` استاندارد شد و قاعده نگاشت kebab-case به کلیدهای .NET مستندسازی شد.

## 0.4.0 (2026-04-07)
- سیم کشی startup برای `ConfigCenterExtension` و `SecretStoreExtension` اضافه شد.
- قراردادهای پیکربندی متمرکز و سکرت در مستندات specs سرویس ثبت شد.

## 0.3.0 (2026-02-17)
- baseline عمومی با محتوای دقیق مبتنی بر منطق سرویس جایگزین شد.
- نکات صریح مسئولیت، وابستگی و سناریوهای منفی به specs اضافه شد.

## 0.2.0 (2026-02-17)
- baseline فایل های `overview`، `contracts` و `acceptance` در سطح سرویس تکمیل شد.

## 0.1.0
- baseline اولیه specs در سطح سرویس ایجاد شد.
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
