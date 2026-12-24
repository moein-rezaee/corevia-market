[English](./agent.md)

# Agent Architecture

## معرفی

این دایرکتوری تعریف و پیکربندی Agents برای پروژه OnlineShop را شامل می‌شود. Agents موجودیت‌های خودمختار هستند که در تکالیف مستندات، تحلیل کد، تست، و استقرار کمک می‌کنند.

## Agents

### Documentation Agent
- **فایل:** `doc-agent.md`
- **الگو:** نگهداری، حسابرسی، و تکامل سیستم مستندات
- **دامنه:** تمام فایل‌های مستندات، specs، و راهنمایی‌ها
- **توانایی‌ها:**
  - حسابرسی کامل repository (لینک‌ها، pairing، بخش‌ها، placeholders)
  - نوشتن و بازنوشت مستندات
  - هماهنگ‌سازی محتوای دو‌زبانه (EN/FA)
  - تولید Changelog و Spec
  - تایید تغییر Governance

### Code Analysis Agent
- **دامنه:** ساختار کد و معماری
- **توانایی‌ها:**
  - تحلیل وابستگی‌های سرویس
  - ارزیابی کیفیت کد
  - نقشه‌کشی مستندات ماژول

## نحوه کار Agents

1. **فعال‌سازی:** Agents توسط الگوهای خاص یا درخواست‌های صریح انسانی فعال می‌شوند
2. **دامنه:** هر Agent دامنه مسئولیت معینی دارد
3. **ایمنی:** فقط تغییرات غیرخطرناک؛ تمرکز بر مستندات
4. **گزارش:** تمام تغییرات با پیام‌های واضح commit شوند

## قوانین تعامل Agent

- Agents MUST از قوانین AGENTS.md (ریشه و سطح سرویس) پیروی کنند
- Agents MUST تغییرات را بر سر audit.sh تایید کنند
- Agents MUST pairing دو‌زبانه (EN/FA) را حفظ کنند
- Agents MUST فایل‌های Version را وقتی تغییرات رفتاری دارند، به‌روز کنند
- Agents MUST تمام تغییرات را در فایل‌های spec مستندات کنند

### قانون منع حذف اطلاعات ووکامرس

- Agent به هیچ‌وجه حق حذف، انتقال به زباله‌دان، حذف دائمی، حذف گروهی یا نابودکردن هیچ داده‌ای در ووکامرس را با استفاده از کلیدها/سکرت‌های API یا هر API دیگری ندارد؛ در هیچ سناریویی.
- این ممنوعیت شامل سفارش‌ها، محصولات، مشتریان، وب‌هوک‌ها، رسانه‌ها، متادیتا و همچنین تست، اسکریپت، diagnostics، retry، cleanup و migration است.
- اجرای هر عملیات destructive فقط پس از اعلام targetها، scope، command، آثار جانبی، برگشت‌پذیری و برنامه rollback و دریافت تأیید صریح کاربر برای همان عملیات، بلافاصله قبل از اجرا، مجاز است.

## توسعه و سفارشی‌سازی

برای ایجاد یک Agent جدید:

1. `{agent-name}-agent.md` را در این دایرکتوری ایجاد کنید
2. scope، activation patterns، و capabilities را تعریف کنید
3. در این فایل ثبت کنید
4. در صورت نیاز، قوانین تایید را به root AGENTS.md اضافه کنید

## مستندات مرتبط

- [Root AGENTS.md](../AGENTS.md) - قوانین governance جهانی
- [Documentation Standard](../docs/standards/DOCUMENTATION_STANDARD.md) - استاندارد محتوا
- [Audit Script](../scripts/docs/audit.sh) - Tooling تایید
- [Change Policy](../scripts/docs/enforce-change-policy.sh) - coupling version/docs/spec

## Purpose
توضیح مختصر منظور این سند.

## Scope
شامل: موارد اصلی
شامل نیست: موارد خارج

## Prerequisites
- مورد الزام اول

## Configuration
تفاصیل پیکربندی.

## Run
1. گام اول
2. گام دوم

## Validation
چگونه تایید کنید.

## Troubleshooting
مسائل رایج و راه‌حل.

## Change Log
- 2026-04-12: ایجاد اولیه

## Ownership
**Owners:** تیم

## Run / Usage

راهنمای اجرا و نحوه استفاده.
## Validation / Verification

فرآیند اعتبارسنجی و تصدیق.
