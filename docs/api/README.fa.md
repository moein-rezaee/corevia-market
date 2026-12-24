[English](./README.md)

# مستندات API

آخرین به‌روزرسانی: 2026-04-12
مالک: Platform Engineering
وضعیت: فعال
نسخه: 1.0.0

## هدف
این دایرکتوری شامل مشخصات API و مستندات نقطه‌های پایانی برای تمام سرویس‌های OnlineShop است.

## محدوده
- نقاط پایانی API هر سرویس
- قراردادهای درخواست/پاسخ
- مدیریت خطا و کدهای وضعیت
- احراز هویت و مجوز
- محدود کردن نرخ و سهمیه‌ها
- نمونه‌های یکپارچه‌سازی

## پیش‌نیازها
- درک مفاهیم REST و gRPC
- آگاهی از نام‌های سرویس و مسئولیت‌های آن‌ها
- توکن Bearer یا کلید API برای تست (در صورت لزوم)

## محتویات

### API سرویس‌ها
هر سرویس مستندات API خود را دارد:

- [identity-api.md](./identity-api.md) - نقاط پایانی IdentityService
- [catalog-api.md](./catalog-api.md) - نقاط پایانی CatalogService
- [basket-api.md](./basket-api.md) - نقاط پایانی BasketService
- [order-api.md](./order-api.md) - نقاط پایانی OrderService
- [payment-api.md](./payment-api.md) - نقاط پایانی PaymentService
- [invoice-api.md](./invoice-api.md) - نقاط پایانی InvoiceService
- [customer-api.md](./customer-api.md) - نقاط پایانی CustomerService
- [notification-api.md](./notification-api.md) - نقاط پایانی NotificationService
- [otp-api.md](./otp-api.md) - نقاط پایانی OTPService

### API‌های میان‌سرویسی
- [gateway-api.md](./gateway-api.md) - مسیریابی و تجمیع Gateway
- [integration-events.md](./integration-events.md) - قراردادهای رویداد بین سرویس‌ها
- [integration-protocols.md](./integration-protocols.md) - قراردادهای gRPC، HTTP و صف پیام

### استانداردهای API
- [ERROR_HANDLING.md](./ERROR_HANDLING.md) - پاسخ‌های خطا و کدهای استاندارد
- [PAGINATION.md](./PAGINATION.md) - استانداردهای صفحه‌بندی
- [VERSIONING.md](./VERSIONING.md) - استراتژی نسخه‌گذاری API
- [AUTHENTICATION.md](./AUTHENTICATION.md) - الگوهای احراز هویت و مجوز

## پیکربندی
- مشخصات Swagger/OpenAPI: `<Service>/docs/openapi.yaml` یا از طریق نقطه انتهایی `/swagger`
- فایل‌های proto gRPC: `<Service>/protos/*.proto`
- مجموعه‌های Postman: `docs/postman/` (یکی برای هر سرویس)
- طرح‌های رویداد یکپارچه‌سازی: `docs/api/events/` یا در `<Service>/docs/specs/`

## اجرا

### برای توسعه‌دهندگانی که یک سرویس را ادغام می‌کنند:
1. سرویس را در این دایرکتوری پیدا کنید
2. مستندات نقطه انتهایی را بخوانید
3. مدیریت خطا و کدهای وضعیت را بررسی کنید
4. الزامات احراز هویت را مرور کنید
5. با مجموعه‌های Postman یا نمونه‌های `curl` تست کنید

### برای مصرف‌کنندگان API (مشارکین خارجی):
1. با [AUTHENTICATION.md](./AUTHENTICATION.md) شروع کنید
2. سرویس خود را در محتویات بالا پیدا کنید
3. فرمت درخواست/پاسخ نقطه انتهایی را مرور کنید
4. ادغام را در محیط آزمایشی تست کنید
5. برای جریان‌های آخر تا آخر به [../integrations/](../integrations/) مراجعه کنید

## تایید
- تمام نقاط پایانی سرویس باید دارای قراردادهای مستندشده باشند
- تمام کدهای خطا باید در ERROR_HANDLING.md درج شوند
- مشخصات Swagger/OpenAPI باید با نقاط پایانی واقعی هماهنگ باشند
- رویدادهای یکپارچه‌سازی باید با قراردادها در specs مطابقت داشته باشند
- اجرای تایید: `scripts/docs/audit.sh`

## عیب‌یابی
- **نقطه انتهایی یافت نشد؟** سرویس README و swagger endpoint را بررسی کنید
- **احراز هویت ناموفق؟** [AUTHENTICATION.md](./AUTHENTICATION.md) را بخوانید
- **پاسخ خطا غیرمنتظره؟** [ERROR_HANDLING.md](./ERROR_HANDLING.md) را بررسی کنید
- **عدم تطابق ساختار رویداد؟** [integration-events.md](./integration-events.md) را بررسی کنید
- **محدود شد؟** سرویس README را برای سرصحافی محدوده نرخ بررسی کنید

## سیاق تغییرات
- 2026-04-12: دایرکتوری مستندات API با ساختار جایگزین ایجاد شد

## مالکیت
- Platform Engineering
- تیم‌های سرویس (برای مستندات API خود)

## مقصد

توضیح کوتاه منظور این سند.

## دامنه

شامل:
- عنصر اول
- عنصر دوم

شامل نیست:
- مورد خارج

## تصدیق

چگونه تایید کنید که درست است.

## تاریخچه تغییرات

- 2026-04-12: ایجاد اولیه

## Purpose

Purpose of this documentation.

## Scope

Includes relevant items.

## Prerequisites

- Required items

## Configuration

Configuration details.

## Run

1. Step one
2. Step two

## Validation

How to verify.

## Troubleshooting

Common issues.

## Change Log

- 2026-04-12: Initial

## Ownership

**Owners:** Team

## Run / Usage

راهنمای اجرا و نحوه استفاده.
## Validation / Verification

فرآیند اعتبارسنجی و تصدیق.