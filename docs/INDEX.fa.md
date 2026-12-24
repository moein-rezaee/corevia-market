[English](./INDEX.md) | [ویکی](./WIKI.fa.md)

# فهرست مستندات

Last Updated: 2026-03-29
Owner: Platform Engineering
Status: Active
Version: 1.1.0

## Purpose
این فایل نقطه ورود اصلی و انسان‌محور برای مستندات مخزن است.

## Scope
- استانداردها و حاکمیت مستندسازی
- مستندات و اسپک‌های سرویس‌ها
- راهنماهای یکپارچه‌سازی مشتری‌محور
- runbookها، auditها و اسناد عملیاتی

## Prerequisites
- آشنایی پایه با ساختار مخزن
- دسترسی به پوشه‌های سرویس‌ها و مسیر `docs/`

## Configuration
- استاندارد مستندسازی:
  - [DOCUMENTATION_STANDARD.md](./standards/DOCUMENTATION_STANDARD.md)
  - [DOCUMENTATION_STANDARD.fa.md](./standards/DOCUMENTATION_STANDARD.fa.md)
- تمپلیت فنی:
  - [TECHNICAL_DOCUMENT_TEMPLATE.md](./templates/TECHNICAL_DOCUMENT_TEMPLATE.md)
  - [TECHNICAL_DOCUMENT_TEMPLATE.fa.md](./templates/TECHNICAL_DOCUMENT_TEMPLATE.fa.md)

## Run / Usage
برای حرکت در مستندات این مسیر را دنبال کنید:

1. اول استانداردها و governance را بخوانید.
2. بعد README سرویس را بخوانید.
3. سپس اسپک‌های همان سرویس را بخوانید.
4. فقط اگر مخاطب بیرونی است سراغ integration guideها بروید.
5. برای کار عملیاتی از runbookها و auditها استفاده کنید.

لینک‌های سریع:
- ویکی curated: [WIKI.fa.md](./WIKI.fa.md)
- audit مستندات: `scripts/docs/audit.sh`

## Validation / Verification
- برای فایل‌های مستنداتی باید جفت فارسی/انگلیسی وجود داشته باشد
- لینک رفت‌وبرگشتی زبان‌ها باید برقرار باشد
- قبل از اتمام کار مستندات، `scripts/docs/audit.sh` اجرا شود

## Troubleshooting
- اگر نمی‌دانید یک سند کجا باید قرار بگیرد:
  - رفتار داخلی سرویس: `README.md` سرویس یا `docs/specs/`
  - onboarding مصرف‌کننده بیرونی: `docs/integrations/` یا `<Service>/docs/integrations/`
  - نگهداری و عملیات: `docs/` یا README سرویس
- اگر سندی تکراری به‌نظر می‌رسد، یک محل canonical نگه دارید و بقیه جاها فقط لینک بدهید

## Change Log
- 2026-03-29: جایگزینی index پراکنده با ناوبری curated و تعریف مسیر روشن برای integration guideها.

## Ownership
- Platform Engineering

## شروع سریع
- استانداردها: [DOCUMENTATION_STANDARD.fa.md](./standards/DOCUMENTATION_STANDARD.fa.md)
- معرفی مخزن: [README.fa.md](../README.fa.md)
- ویکی curated: [WIKI.fa.md](./WIKI.fa.md)

## سرویس‌ها
- [Gateway](../Gateway/README.fa.md)
- [IdentityService](../IdentityService/README.fa.md)
- [OTPService](../OTPService/README.fa.md)
- [NotificationService](../NotificationService/README.fa.md)
- [CustomerService](../CustomerService/README.fa.md)
- [CatalogService](../CatalogService/README.fa.md)
- [BasketService](../BasketService/README.fa.md)
- [OrderService](../OrderService/README.fa.md)
- [InvoiceService](../InvoiceService/README.fa.md)
- [PaymentService (corevia-payment)](https://gitlab.example.invalid/corevia/payment/-/blob/develop/README.fa.md)
- [SepidarGateway](../SepidarGateway/README.fa.md)

## اسپک‌های سرویس
- [اسپک‌های عمومی](./specs/README.fa.md)
- [اسپک‌های Identity](../IdentityService/docs/specs/README.fa.md)
- [شواهد پیاده‌سازی Runtime MCP در Identity](../IdentityService/docs/specs/mcp-runtime-implementation-evidence.fa.md)
- [اسپک‌های Payment (corevia-payment)](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/README.fa.md)
- [اسپک‌های Order](../OrderService/docs/specs/README.fa.md)
- [اسپک‌های Invoice](../InvoiceService/docs/specs/README.fa.md)

## رودمپ‌ها
- [رودمپ یکپارچه پرداخت مارکت و UI نیک‌پلاس](./roadmaps/market-payment-profile-roadmap.fa.md)
- [رودمپ Adapter sibling MCP در IdentityService](./roadmaps/services/identity-service-mcp-roadmap.fa.md)
- [تصمیم‌های پرداخت، پروفایل و ثبت‌نام مارکت](./decisions/market-payment-profile-decision-log.fa.md)
- [تصمیم‌های معماری MCP در IdentityService](./decisions/identity-service-mcp-decision-log.fa.md)

## یکپارچه‌سازی مشتری‌محور
- [راهنماهای integration سرویس Identity](../IdentityService/docs/integrations/README.fa.md)
- [راهنمای M2M برای NopCommerce](../IdentityService/docs/integrations/NOPCOMMERCE_M2M_INTEGRATION.fa.md)

## عملیات و audit
- [وضعیت فعلی](./CURRENT_STATUS.fa.md)
- [برنامه اقدام اولویت‌دار](./PRIORITY_ACTION_PLAN.fa.md)
- [ممیزی معماری](./ARCHITECTURE_AUDIT.fa.md)
- [گزارش نهایی audit کد](./CODE_AUDIT_FINAL_REPORT.fa.md)
- [ممیزی زیرساخت بک‌اند](./BACKEND_INFRASTRUCTURE_AUDIT.fa.md)
- [ممیزی وضعیت پرداخت](./PAYMENT_STATUS_AUDIT.fa.md)
- [رفع اشکال seed](./SEEDING_TROUBLESHOOTING.fa.md)

## کتابخانه‌های مشترک و اسکریپت‌ها
- shared:
  - [Swagger](../shared/Swagger/README.fa.md)
  - [ErrorHandling](../shared/ErrorHandling/README.fa.md)
  - [JwtSecurityExtension](../shared/JwtSecurityExtension/README.fa.md)
  - [ServiceAuthExtension](../shared/ServiceAuthExtension/README.fa.md)
- scripts:
  - [scripts/README.fa.md](../scripts/README.fa.md)
  - [ثبت دستگاه](../scripts/device-register/README.fa.md)
  - [خواندن OTP](../scripts/otp-reader/README.fa.md)
  - [رفرش توکن](../scripts/refresh-token/README.fa.md)
