[English](./WIKI.md) | [فهرست](./INDEX.fa.md)

# ویکی مستندات

Last Updated: 2026-03-29
Owner: Platform Engineering
Status: Active
Version: 1.1.0

## Purpose
این ویکی لایه ناوبری curated برای کل مجموعه مستندات است و عمداً فقط به اسناد مهم و کاربردی لینک می‌دهد، نه اینکه همه فایل‌های markdown مخزن را dump کند.

## Scope
- onboarding تیم
- کشف مستندات سرویس‌ها
- کشف integration guideهای مشتری‌محور
- ناوبری عملیاتی و audit

## Prerequisites
- اگر تازه‌وارد هستید اول README مخزن را بخوانید
- قبل از رفتن سراغ specs، README سرویس را بخوانید

## Configuration
- قواعد مستندسازی در [DOCUMENTATION_STANDARD.fa.md](./standards/DOCUMENTATION_STANDARD.fa.md) تعریف شده‌اند
- specهای عمومی در [docs/specs](./specs/README.fa.md) و specهای سرویس در `<Service>/docs/specs/` نگهداری می‌شوند
- integration guideهای مشتری‌محور در `docs/integrations/` یا `<Service>/docs/integrations/` قرار می‌گیرند

## Run / Usage
مسیرهای پیشنهادی مطالعه:

### توسعه‌دهنده جدید
- [README.fa.md](../README.fa.md)
- [INDEX.fa.md](./INDEX.fa.md)
- README سرویس مربوطه
- specs همان سرویس

### تغییر فنی در بک‌اند
- README سرویس
- specs سرویس
- README کتابخانه مشترک مربوطه اگر تغییر از shared extension استفاده می‌کند
- اگر تغییر cross-cutting است، audit یا سند معماری مرتبط

### integration برای مشتری یا شریک
- [راهنماهای integration سرویس Identity](../IdentityService/docs/integrations/README.fa.md)
- [راهنمای M2M برای NopCommerce](../IdentityService/docs/integrations/NOPCOMMERCE_M2M_INTEGRATION.fa.md)

### عیب‌یابی عملیاتی
- [CURRENT_STATUS.fa.md](./CURRENT_STATUS.fa.md)
- [SEEDING_TROUBLESHOOTING.fa.md](./SEEDING_TROUBLESHOOTING.fa.md)
- README سرویس
- audit مرتبط

## Validation / Verification
- برای اعتبارسنجی ساختار و لینک‌های زبانی از `scripts/docs/audit.sh` استفاده کنید
- همیشه به سند canonical لینک بدهید و از تکرار محتوا پرهیز کنید

## Troubleshooting
- اگر سندی را پیدا نمی‌کنید:
  - اول README سرویس را چک کنید
  - بعد `docs/specs/` همان سرویس را ببینید
  - بعد بروید سراغ integration guideها یا `docs/` ریشه
- اگر یک customer-facing guide در ریشه سرویس افتاده، آن را به `<Service>/docs/integrations/` منتقل کنید

## Change Log
- 2026-03-29: جایگزینی فهرست خام فایل‌ها با مسیرهای ناوبری curated.

## Ownership
- Platform Engineering

## لینک‌های curated

### استانداردها
- [استاندارد مستندسازی](./standards/DOCUMENTATION_STANDARD.fa.md)
- [تمپلیت مستند فنی](./templates/TECHNICAL_DOCUMENT_TEMPLATE.fa.md)

### سرویس‌های اصلی
- [IdentityService](../IdentityService/README.fa.md)
- [CatalogService](../CatalogService/README.fa.md)
- [BasketService](../BasketService/README.fa.md)
- [OrderService](../OrderService/README.fa.md)
- [InvoiceService](../InvoiceService/README.fa.md)
- [PaymentService (corevia-payment)](https://gitlab.example.invalid/corevia/payment/-/blob/develop/README.fa.md)
- [Gateway](../Gateway/README.fa.md)
- [SepidarGateway](../SepidarGateway/README.fa.md)

### اسپک‌ها
- [اسپک‌های عمومی](./specs/README.fa.md)
- [اسپک‌های Payment (corevia-payment)](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/README.fa.md)
- [اسپک‌های Order](../OrderService/docs/specs/README.fa.md)
- [اسپک‌های Invoice](../InvoiceService/docs/specs/README.fa.md)
- [اسپک‌های Identity](../IdentityService/docs/specs/README.fa.md)

### یکپارچه‌سازی مشتری‌محور
- [راهنماهای integration سرویس Identity](../IdentityService/docs/integrations/README.fa.md)
- [راهنمای M2M برای NopCommerce](../IdentityService/docs/integrations/NOPCOMMERCE_M2M_INTEGRATION.fa.md)

### عملیات
- [وضعیت فعلی](./CURRENT_STATUS.fa.md)
- [برنامه اقدام اولویت‌دار](./PRIORITY_ACTION_PLAN.fa.md)
- [ممیزی معماری](./ARCHITECTURE_AUDIT.fa.md)
- [گزارش نهایی audit کد](./CODE_AUDIT_FINAL_REPORT.fa.md)
- [ممیزی وضعیت پرداخت](./PAYMENT_STATUS_AUDIT.fa.md)
- [رفع اشکال seeding](./SEEDING_TROUBLESHOOTING.fa.md)

### کتابخانه‌های مشترک و اسکریپت‌ها
- [shared/Swagger](../shared/Swagger/README.fa.md)
- [shared/ErrorHandling](../shared/ErrorHandling/README.fa.md)
- [shared/ServiceAuthExtension](../shared/ServiceAuthExtension/README.fa.md)
- [scripts/README.fa.md](../scripts/README.fa.md)
- [ثبت دستگاه](../scripts/device-register/README.fa.md)
- [خواندن OTP](../scripts/otp-reader/README.fa.md)
