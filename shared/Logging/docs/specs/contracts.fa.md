[English](./contracts.md)

# مشخصات Contracts برای Logging

## قرارداد عمومی
- متد extension مربوط به dependency injection و abstractionهای خروجی، سطح قرارداد عمومی این اکستنشن هستند.

## قرارداد رفتاری
- رفتار اکستنشن باید backward compatible بماند مگر اینکه به‌صورت صریح نسخه‌دهی شود.
- اعتبارسنجی provider/configuration باید سریع و با خطای شفاف انجام شود.
- `AddLoggingExtension()` باید console logging را فعال نگه دارد.
- وقتی `COREVIA_LOG_DIR` تنظیم شده و خالی نیست، `AddLoggingExtension()` باید file logger اضافه کند که لاگ‌های خود سرویس را در فایل `service.log` زیر همان مسیر بنویسد.
- file logging باید مسیر هدف را در صورت نبودن بسازد و اجازه read هم‌زمان برای ابزارهای پشتیبانی/installer بدهد.
- `service.log` باید به‌صورت پیش‌فرض در ۵۰ مگابایت rotate شود و archive نگه ندارد؛ متغیرهای `COREVIA_LOG_MAX_BYTES` و `COREVIA_LOG_RETENTION` می‌توانند این مقادیر را override کنند.
- فایل `service.log` بزرگ موجود باید هنگام startup provider بلافاصله normalize شود و cleanup نباید به لاگ بعدی وابسته باشد.
- وقتی `COREVIA_LOG_DIR` وجود ندارد، file logging باید غیرفعال بماند و رفتار console-only قبلی حفظ شود.

- خارج از Production حداقل سطح Information بدون category suppression اضافه حفظ می‌شود.
- در Production، categoryهای `Microsoft.AspNetCore`، `Microsoft.EntityFrameworkCore`، `System.Net.Http.HttpClient` و `Ocelot` حداقل Warning هستند.
- Informationهای متعلق به خود برنامه در Production فعال می‌مانند.

## قرارداد سازگاری
- باید با سرویس‌های مصرف‌کننده‌ای که از API عمومی فعلی استفاده می‌کنند سازگار بماند.
- تغییرات breaking نیازمند version bump و به‌روزرسانی changelog/spec است.

## آخرین به‌روزرسانی
- 2026-06-17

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
