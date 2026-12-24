[English](./acceptance.md) | [فارسی](./acceptance.fa.md)

# مشخصات پذیرش NotificationService

## سناریوهای پیامک و پوش
- پیامک موفق همراه `pushUserId` باید پوش متناظر با متن قالب‌شده را ارسال کند.
- نبود subscription یا خطای provider پوش همچنان باید موفقیت پیامک را برگرداند.
- OTP در نبود Push همچنان SMS موفق دارد؛ در صورت وجود subscription تأییدشده، کد به‌صورت best-effort از Push هم ارسال می‌شود.
- با storage پایدار، restart سرویس subscriptionها را حذف نمی‌کند.

## سناریوهای مثبت
- سناریوهای اصلی خواندن، payload و status مورد انتظار را برمی گردانند.
- سناریوهای اصلی نوشتن، داده را پایدار می کنند و پاسخ موفق معتبر می دهند.

## سناریوهای منفی
- شماره تلفن نامعتبر یا مسدود باید به صورت قطعی خطای `400` برگرداند.
- timeout در پروایدر باید به قرارداد خطای پایدار نگاشت شود.
- نبودن `VAPID_SUBJECT`، `VAPID_PUBLIC_KEY` یا `VAPID_PRIVATE_KEY` باید startup را با exception شفاف متوقف کند.

## سناریوهای عملیاتی
- سرویس با env و compose مورد انتظار بالا می آید.
- endpoint سلامت (`/health`) در بار عادی پایدار می ماند.
- سیم کشی `ConfigCenterExtension` و `SecretStoreExtension` بدون تغییر قرارداد بیرونی API فعال است.
- `ConfigLoaderExtension` همچنان قبل از bind شدن optionها و قبل از registrationهای JWT/SMS/push اجرا می شود.
- startup نباید به خاطر خالی بودن یا نامعتبر بودن `NotificationService.Api/appsettings.json` متوقف شود.
- چک لیست migration زمان اجرا نتایج audit محلی را ثبت می کند و در نبود دسترسی runtime، verify بیرونی Consul/Vault/discovery را به صورت blocked اعلام می کند.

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
