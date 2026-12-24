[English](./README.md)

# مستندات AI و عامل

آخرین به‌روزرسانی: 2026-04-12
مالک: Platform Engineering
وضعیت: فعال
نسخه: 1.0.0

## هدف
این دایرکتوری شامل مستندات و راهنمایی برای عامل‌های AI، LLM‌ها و ابزارهای خودکار کار با پایگاه کد OnlineShop است.

## محدوده
- قوانین رفتار عامل و سیاست‌ها
- ساختار مستندات برای قابل‌فهمی‌عامل AI
- الگوهای کد مطلوب برای درک AI
- هم‌پوشانی‌عامل‌های AI مبتنی بر بسط
- مهندسی Prompt برای این پایگاه کد
- تایید و حفاظت‌عامل‌های برای کد تولید شده توسط AI

## پیش‌نیازها
- درک ساختار پروژه
- آشنایی با فایل‌های AGENTS.md
- آگاهی از قابلیت و محدودیت‌های AI
- تجربه بررسی کد و Gate‌های کیفیت

## محتویات

### پیکربندی عامل
- [AGENTS_OVERVIEW.md](./AGENTS_OVERVIEW.md) - نمای کلی عامل‌های فعال در پروژه
- [DOC_AGENT_RULES.md](./DOC_AGENT_RULES.md) - قوانین عامل اپدیت خودکار مستندات
- [CODE_AGENT_RULES.md](./CODE_AGENT_RULES.md) - قوانین عامل‌های تولید کد
- [AGENT_CUSTOMIZATION.md](./AGENT_CUSTOMIZATION.md) - چگونگی سفارشی‌کردن رفتار عامل

### مستندات مطلوب برای AI
- [DOCUMENTATION_FOR_AI.md](./DOCUMENTATION_FOR_AI.md) - چگونگی ساختار مستندات برای درک AI
- [CODE_PATTERNS_FOR_AI.md](./CODE_PATTERNS_FOR_AI.md) - الگوهای کد که AI یاد می‌گیرد
- [AMBIGUITY_RESOLUTION.md](./AMBIGUITY_RESOLUTION.md) - حذف ابهام در specs

### مهندسی Prompt
- [PROMPT_LIBRARY.md](./PROMPT_LIBRARY.md) - Prompt‌های موثر برای این پایگاه کد
- [DOMAIN_CONTEXT.md](./DOMAIN_CONTEXT.md) - بریدنی مربوط به دانش دامنه برای Prompt
- [BOUNDED_CONTEXTS.md](./BOUNDED_CONTEXTS.md) - مرزهای سرویس برای درک AI

### کیفیت و تایید
- [AI_GENERATED_CODE_CHECKLIST.md](./AI_GENERATED_CODE_CHECKLIST.md) - چک‌لیست بررسی کد برای خروجی AI
- [AGENT_FAILURE_MODES.md](./AGENT_FAILURE_MODES.md) - اشتباهات عامل رایج و نحوه جلوگیری
- [VALIDATION_RULES.md](./VALIDATION_RULES.md) - تایید خودکار برای تغییرات AI

## پیکربندی
- `docs/.instructions.md` - دستورالعمل جهانی برای تمام عامل‌ها
- `<Service>/AGENTS.md` - قوانین عامل مخصوص سرویس
- `scripts/ai/` - اسکریپت‌های و ابزارهای مربوط به AI
- مرحله تایید خط لوله CI/CD برای تغییرات AI

## اجرا

### برای عامل‌های AI:
1. `docs/.instructions.md` را برای قوانین جهانی بخوانید
2. `<Service>/AGENTS.md` را برای قوانین مخصوص سرویس بخوانید
3. هنگام خواندن مستندات پروژه به [DOCUMENTATION_FOR_AI.md](./DOCUMENTATION_FOR_AI.md) مراجعه کنید
4. برای الگوهای موثر به [PROMPT_LIBRARY.md](./PROMPT_LIBRARY.md) مراجعه کنید

### برای توسعه‌دهندگانی که عامل را راهنمایی می‌کنند:
1. [AGENT_CUSTOMIZATION.md](./AGENT_CUSTOMIZATION.md) را خوانید تا رفتار عامل را تنظیم کنید
2. از [PROMPT_LIBRARY.md](./PROMPT_LIBRARY.md) برای Prompt موثر استفاده کنید
3. قبل از Merge کد تولید شده توسط AI را بر اساس [AI_GENERATED_CODE_CHECKLIST.md](./AI_GENERATED_CODE_CHECKLIST.md) بررسی کنید
4. خرابی‌های عامل را به [AGENT_FAILURE_MODES.md](./AGENT_FAILURE_MODES.md) گزارش داده‌د

### برای بررسی کد:
1. کد تولید شده توسط AI را بر اساس [AI_GENERATED_CODE_CHECKLIST.md](./AI_GENERATED_CODE_CHECKLIST.md) بررسی کنید
2. با [VALIDATION_RULES.md](./VALIDATION_RULES.md) تایید کنید
3. بر اساس [DOCUMENTATION_FOR_AI.md](./DOCUMENTATION_FOR_AI.md) مستندات به‌روز شد

## تایید
- تضاد قانون عامل در CI/CD بررسی‌ شد
- کد تولید شدهتوسط AI تمام Linting و تست معمولی را پاس می‌کند
- مستندات به هر تغییر کد به‌روز می‌شود
- بدون مستندات ابهام‌دار یا Orphan docs
- تایید: `scripts/ai/validate.sh` (در صورت دسترسی)

## عیب‌یابی
- **عامل تصمیمات غلطی می‌گیرد؟** [AGENT_FAILURE_MODES.md](./AGENT_FAILURE_MODES.md) را بررسی کنید
- **عامل مستندات درست را پیدا نمی‌کند؟** [DOCUMENTATION_FOR_AI.md](./DOCUMENTATION_FOR_AI.md) را بهبود بخشید
- **کد تولید شده توسط عامل تست را ناموفق می‌کند؟** [AI_GENERATED_CODE_CHECKLIST.md](./AI_GENERATED_CODE_CHECKLIST.md) را بررسی کنید
- **الزامات ابهام‌دار عامل را اشتباه می‌فهمند؟** با استفاده از [AMBIGUITY_RESOLUTION.md](./AMBIGUITY_RESOLUTION.md) ساده کنید

## سیاق تغییرات
- 2026-04-12: دایرکتوری مستندات AI با ساختار جایگزین ایجاد شد

## مالکیت
- Platform Engineering
- تیم AI / ML (در صورت لزوم)
- کیفیت کد و DevOps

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