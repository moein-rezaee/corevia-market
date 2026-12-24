[English](./README.md)

# مستندات معماری

آخرین به‌روزرسانی: 2026-04-12
مالک: Platform Engineering
وضعیت: فعال
نسخه: 1.0.0

## هدف
این دایرکتوری شامل مستندات معماری سطح بالا برای پلتفرم ریزسرویس OnlineShop است.

## محدوده
- نمای کلی معماری سیستم
- نمودارهای تعامل سرویس‌ها
- الگوهای جریان داده و یکپارچه‌سازی
- معماری استقرار
- توپولوژی شبکه و زیرساخت

## پیش‌نیازها
- آشنایی با مفاهیم ریزسرویس‌ها
- درک پایه‌ای از مرزهای سرویس
- آگاهی از ساختار پروژه (مراجعه کنید به [README.md](.../README.md))

## محتویات

### معماری اصلی
- [ARCHITECTURE_OVERVIEW.md](./OVERVIEW.md) - طراحی سیستم و توپولوژی سرویس
- [SERVICE_INTERACTIONS.md](./SERVICE_INTERACTIONS.md) - نحوه ارتباط و یکپارچه‌سازی سرویس‌ها
- [DATA_FLOW.md](./DATA_FLOW.md) - حرکت داده‌ها در سرتاسر سرویس‌ها
- [DEPLOYMENT_ARCHITECTURE.md](./DEPLOYMENT_ARCHITECTURE.md) - ساختار استقرار تولید
- [NETWORKING.md](./NETWORKING.md) - توپولوژی شبکه و تنظیم Docker Compose

### الگوها و طراحی
- [CQRS_PATTERN.md](./CQRS_PATTERN.md) - استفاده از الگوی Command Query Responsibility Segregation
- [EVENT_DRIVEN_DESIGN.md](./EVENT_DRIVEN_DESIGN.md) - الگوهای معماری رانده شده توسط رویداد
- [API_GATEWAY_PATTERN.md](./API_GATEWAY_PATTERN.md) - انجام مسیریابی و تجمیع Gateway

### مستندات
- برای فهرست کامل مستندات مراجعه کنید به [../INDEX.fa.md](../INDEX.fa.md)
- برای استانداردهای کدنویسی و مستندات مراجعه کنید به [../guidelines/](../guidelines/)

## پیکربندی
- نمودارهای معماری: به صورت فایل‌های `.drawio` در این دایرکتوری ذخیره می‌شوند
- نمودارهای توالی: فایل‌های `sequence_*.md` با نحو Mermaid
- رکوردهای تصمیم: فایل‌های `ADR_*.md`

## اجرا
1. **برای درک سیستم:** با [ARCHITECTURE_OVERVIEW.md](./OVERVIEW.md) شروع کنید
2. **برای یکپارچه‌سازی سرویس:** [SERVICE_INTERACTIONS.md](./SERVICE_INTERACTIONS.md) را بخوانید
3. **برای استقرار:** [DEPLOYMENT_ARCHITECTURE.md](./DEPLOYMENT_ARCHITECTURE.md) را بخوانید
4. **برای الگوی خاص:** نام الگو را در این دایرکتوری جستجو کنید

## تایید
- مستندات معماری باید با پیاده‌سازی کد واقعی هماهنگ باشند
- تعاملات سرویس باید با اشتراک‌های رویداد یکپارچه‌سازی منطبق باشد
- نمودارهای استقرار باید با پیکربندی‌های واقعی docker-compose و infrastracture منطبق باشد
- اجرای تایید: `scripts/docs/audit.sh`

## عیب‌یابی
- **ارتباط سرویس ناموفق؟** [SERVICE_INTERACTIONS.md](./SERVICE_INTERACTIONS.md) را بررسی کنید
- **داده جریان نمی‌یابد؟** [DATA_FLOW.md](./DATA_FLOW.md) را بررسی کنید
- **مشکلات شبکه؟** [NETWORKING.md](./NETWORKING.md) را بررسی کنید
- **مشکلات استقرار؟** [DEPLOYMENT_ARCHITECTURE.md](./DEPLOYMENT_ARCHITECTURE.md) را بررسی کنید

## سیاق تغییرات
- 2026-04-12: دایرکتوری مستندات معماری با ساختار جایگزین ایجاد شد

## مالکیت
- Platform Engineering
- رهبران معماری سرویس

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