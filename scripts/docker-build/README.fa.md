# 🐳 Docker Build Tool (فارسی)

[English](./README.md) | [فارسی](./README.fa.md)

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
- لیست سرویس‌های پشتیبانی‌شده باید با `scripts/docker-build/build.sh` هم‌راستا بماند.

- مقصد canonical رجیستری خصوصی `nexus.example.invalid:8083` است.
- مقصد پیش‌فرض NuGet برابر `http://nexus.example.invalid:8081/repository/nuget-group/index.json` است.
- برای restore خصوصی، `NEXUS_USER` و `NEXUS_PASSWORD` باید فقط در runtime تنظیم شوند.
- `NuGet.config` ردیابی‌شده credential ندارد؛ build با BuildKit آن را به‌صورت secret موقت دریافت می‌کند.

## Run / Usage
- برای تصمیم‌گیری سریع از این نسخه فارسی استفاده کنید.
- برای جزئیات اجرایی کامل به نسخه انگلیسی لینک‌شده مراجعه کنید.

نمونه build سرویس Identity:

```bash
NEXUS_USER=admin NEXUS_PASSWORD="$NEXUS_PASSWORD" ./build.sh identity-service
```

در این مسیر secret به Docker BuildKit داده می‌شود و در image layer یا `NuGet.config` ذخیره نمی‌شود.

## Validation / Verification
- هم‌راستایی فارسی/انگلیسی باید در هر تغییر حفظ شود.
- صحت لینک زبان مقابل در هر دو فایل بررسی شود.

## Troubleshooting
- اگر محتوای فارسی ناقص بود، نسخه انگلیسی مرجع قطعی است.
- اختلاف محتوایی باید در همان تغییر اصلاح شود.

## Change Log
- 2026-09-22: اشاره‌ی `woosync-service` از توضیح لیست سرویس‌های پشتیبانی‌شده حذف شد؛ `WooSyncService` کاملاً از مونوریپو حذف و به‌عنوان provider ووکامرس به ریپوی `corevia-sync` منتقل شد.
- 2026-04-08: حذف محتوای mirror انگلیسی از فایل فارسی و استانداردسازی ساختار فارسی.

## Ownership
- Platform Engineering
