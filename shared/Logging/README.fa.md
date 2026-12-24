# Logging (فارسی)

[English](./README.md) | [فارسی](./README.fa.md)

Metadata:
- Last Updated: 2026-08-28
- Owner: Platform Engineering
- Status: Active
- Version: 1.1.1

## Purpose
این نسخه فارسی بازبینی و یکپارچه‌سازی شده و به‌عنوان مرجع فارسی نگهداری می‌شود.

## Scope
- ارائه خلاصه فارسی از هدف و کاربرد سند
- ارجاع مستقیم به نسخه انگلیسی برای جزئیات کامل فنی

## Prerequisites
- آشنایی با ساختار مونو‌ریپو
- دسترسی به نسخه انگلیسی سند متناظر

## Configuration
- اصطلاحات و کلیدها مطابق قراردادهای پروژه حفظ می‌شوند.
- نام‌ها و قراردادهای فنی بدون تغییر در ترجمه نگه داشته می‌شوند.
- اگر نصب native service مقدار `COREVIA_LOG_DIR` را تنظیم کند، اکستنشن لاگ runtime خود سرویس را در فایل `service.log` همان مسیر می‌نویسد.

## Run / Usage
- برای تصمیم‌گیری سریع از این نسخه فارسی استفاده کنید.
- برای جزئیات اجرایی کامل به نسخه انگلیسی لینک‌شده مراجعه کنید.
- مسیر لاگ سرویس در نصب native: `<COREVIA_LOG_DIR>/service.log`

برای Transportهای Process که stdout را به Frameهای پروتکل اختصاص می‌دهند، بعد از Registration لاگ برنامه را فقط روی stderr نگه دارید:

```csharp
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
```

## Validation / Verification
- هم‌راستایی فارسی/انگلیسی باید در هر تغییر حفظ شود.
- صحت لینک زبان مقابل در هر دو فایل بررسی شود.

## Troubleshooting
- اگر محتوای فارسی ناقص بود، نسخه انگلیسی مرجع قطعی است.
- اختلاف محتوایی باید در همان تغییر اصلاح شود.

## Change Log
- 2026-06-17: نسخه 1.0.1 با فایل‌لاگ اختیاری مبتنی بر `COREVIA_LOG_DIR` برای نصب‌های native service اضافه شد.

- 2026-08-28: نسخه 1.1.1 راهنمای لاگ‌نویسی stderr-only را برای Transportهایی مانند MCP `stdio` اضافه کرد.
- 2026-04-08: حذف محتوای mirror انگلیسی از فایل فارسی و استانداردسازی ساختار فارسی.

## Ownership
- Platform Engineering
