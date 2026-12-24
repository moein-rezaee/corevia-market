[English](./overview.md) | [فارسی](./overview.fa.md)

# مشخصات نمای کلی NotificationService

## قرارداد پیامک و پوش
- پس از موفقیت پیامک پرداخت، در صورت وجود `PushUserId`، اعلان پوش به صورت best-effort ارسال می‌شود.
- متن پوش با همان پارامترهای پیامک و از قالب‌های `NotificationPush:Templates` ساخته می‌شود.
- خطای پوش یا نبود subscription نباید نتیجه موفق پیامک را تغییر دهد.
- کلیدهای VAPID فقط از Vault/Environment می‌آیند و اکستنشن‌های مشترک تغییر نمی‌کنند.

## قرارداد OTP ترکیبی
- OTP همچنان از طریق SMS ارسال می‌شود و برای subscriptionهای قبلاً تأییدشده، Push مکمل نیز ارسال می‌گردد.
- subscription فقط با JWT معتبر به `UserId` و شماره موبایل متصل می‌شود.
- subscriptionها در فایل پایدار `PUSH_SUBSCRIPTIONS_DB_PATH` نگهداری می‌شوند.

## محدوده
- سرویس: `NotificationService`
- پورت پیش فرض: `5260`
- پیشوند API: `v1/api`

## مسئولیت ها
- ارسال پیامک
- ارسال اعلان پوش
- مدیریت abstraction پروایدرها و fallback

## وابستگی های کلیدی
- `SmsProvider`
- پشته پوش
- `Gateway`
- `ConfigCenterExtension` برای کانفیگ غیرحساس متمرکز (پروایدر فعلی: Consul)
- `SecretStoreExtension` برای مدیریت سکرت (پروایدر فعلی: Vault)
- `ConfigLoaderExtension` برای bootstrap کردن کانفیگ متمرکز در `IConfiguration`

## قاعده معماری
- مرزبندی `Api`، `Application`، `Domain` و `Infrastructure` باید حفظ شود.
- الگوی CQRS و Vertical Slice در handlerها باید پایدار بماند.
- bootstrap مربوط به push باید در صورت نبودن سکرت‌های ضروری `VAPID_*` بعد از merge کانفیگ‌ها fail-fast باشد.

## آخرین به روزرسانی
- 2026-04-13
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
