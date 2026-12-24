# Monorepo Overview Spec (فارسی)

[English](./overview.md) | [فارسی](./overview.fa.md)

## Purpose
این نسخه فارسی بازبینی و یکپارچه‌سازی شده و به‌عنوان مرجع فارسی نگهداری می‌شود.

## Scope
- ارائه خلاصه فارسی از هدف و کاربرد سند
- ارجاع مستقیم به نسخه انگلیسی برای جزئیات کامل فنی
- مستندات اصلی ریپو به‌صورت Markdown دوزبانه در `docs/` نگهداری می‌شوند.
- فایل‌های منبع مستندات و کنترل‌های governance در ریپو باقی می‌مانند؛ انتشار خارج از این ریپو انجام می‌شود.

## Prerequisites
- آشنایی با ساختار مونو‌ریپو
- دسترسی به نسخه انگلیسی سند متناظر

## Architecture Contract
- Clean Architecture boundaries are mandatory.
- CQRS + Vertical Slice patterns are supported simultaneously in service design.
- Shared extensions are used for cross-cutting concerns (logging, error handling, swagger, cache, etc.).
- آداپترهای پیام‌رسان اشتراکی می‌توانند یکپارچه‌سازی‌های provider-based (برای مثال یک بات پیام‌رسان) را از طریق قرارداد port/adapter در `shared/` اضافه کنند.

## Change Governance
- هر تغییر behavior/config/deployment باید اثر version bump را ارزیابی کند.
- gate حاکمیتی CI در سطح مخزن بخشی از همین قرارداد است: pipeline مربوط به merge request باید مستقل از deploy pipeline قابل اجرا باشد و build/deploy نباید بتواند از pre-build governance checks عبور کند.
- تغییرات منبع مستندات باید ساختار Markdown، جفت‌های دوزبانه، لینک‌ها و کنترل‌های governance را حفظ کنند؛ انتشار بخشی از قرارداد CI این ریپو نیست.

## سیاست لاگ Production
- همه سرویس‌های Compose بک‌اند از rotation درایور `json-file` با سقف پنج فایل ۲۰ مگابایتی استفاده می‌کنند.
- لاگ‌های Information برنامه حفظ می‌شوند، اما diagnostics مربوط به framework، Entity Framework، HTTP client و Ocelot در Production حداقل سطح Warning دارند.
- curl تشخیصی downstream سپیدار فقط در سطح Debug ساخته و ثبت می‌شود و Authorization همچنان mask می‌ماند.

## Runtime Migration Flow
- مهاجرت به runtime متمرکز یک workflow حاکمیتی است و نباید به شکل ad-hoc انجام شود.
- دپلوی NotificationService subscriptionهای Push را در `/data` پایدار نگه می‌دارد و کلید مشتق‌شده `push-subscriptions-db-path` را قبل از restart در Consul sync می‌کند.
- هر migration/onboarding باید این موارد را پوشش دهد:
  - audit فایل‌های runtime محلی (`appsettings.json`، `.env` واقعی، compose، `Program.cs` و option classها)،
  - حذف keyهای بلااستفاده و duplicate از فایل‌های local،
  - دسته‌بندی مقادیر بین configهای Consul، secretهای Vault و metadataهای service discovery در Consul،
  - رعایت قرارداد نام‌گذاری متمرکز،
  - inject شدن مقادیر در `IConfiguration` از طریق `ConfigLoaderExtension`,
  - cleanup نهایی فایل‌های runtime محلی بعد از migration،
  - اجرای smoke test برای حداقل یک endpoint وابسته به config/secret.
- Service discovery در Consul بخشی از همین migration است و نباید به‌عنوان کار follow-up اختیاری در نظر گرفته شود.

## Configuration
- اصطلاحات و کلیدها مطابق قراردادهای پروژه حفظ می‌شوند.
- نام‌ها و قراردادهای فنی بدون تغییر در ترجمه نگه داشته می‌شوند.

## Run / Usage
- برای تصمیم‌گیری سریع از این نسخه فارسی استفاده کنید.
- برای جزئیات اجرایی کامل به نسخه انگلیسی لینک‌شده مراجعه کنید.

## Validation / Verification
- هم‌راستایی فارسی/انگلیسی باید در هر تغییر حفظ شود.
- صحت لینک زبان مقابل در هر دو فایل بررسی شود.

## Troubleshooting
- اگر محتوای فارسی ناقص بود، نسخه انگلیسی مرجع قطعی است.
- اختلاف محتوایی باید در همان تغییر اصلاح شود.

## Change Log
- 2026-04-08: حذف محتوای mirror انگلیسی از فایل فارسی و استانداردسازی ساختار فارسی.

## Ownership
- Platform Engineering

## Last Updated
- 2026-08-05
