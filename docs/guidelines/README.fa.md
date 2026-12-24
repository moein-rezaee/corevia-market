[English](./README.md)

# راهنمایی مهندسی

آخرین به‌روزرسانی: 2026-04-12
مالک: Platform Engineering
وضعیت: فعال
نسخه: 1.0.0

## هدف
این دایرکتوری شامل راهنمایی کدنویسی، مستندات و یکپارچه‌سازی عملی برای پروژه OnlineShop است.

## محدوده
- راهنمایی سبک کد و معماری
- استانداردهای مستندات (مرجع اصلی: DOCUMENTATION_STANDARD.md)
- جریان Git و استراتژی انشعاب
- چک‌لیست بررسی PR
- انتظارات تست و کیفیت
- روال‌های استقرار و عملی

## پیش‌نیازها
- آشنایی با ساختار پروژه
- درک C#، TypeScript و Docker
- دسترسی به ابزارهای مشترک (GitLab، Jira، Slack)

## محتویات

### مستندات
- [DOCUMENTATION_STANDARD.md](../standards/DOCUMENTATION_STANDARD.md) **(الزامی)** - قوانین مستندات اصلی
- STYLE_GUIDE.md - سبک و تن برای مستندات فنی
- TEMPLATE_USAGE.md - چگونگی استفاده از الگوهای مستندات

### کیفیت کد
- CODE_STYLE.md - کنوانسیون‌های کدنویسی ویژه‌ی زبان
- ARCHITECTURE_PRINCIPLES.md - اصول معماری تمیز، CQRS، الگوهای Vertical Slice
- TESTING_STANDARDS.md - انتظارات تست واحد، یکپارچه و E2E
- SECURITY_GUIDELINES.md - احراز هویت، مجوز و حفاظت داده‌ها

### Git و جریان کار
- GIT_WORKFLOW.md - استراتژی انشعاب (GitFlow/trunk-based)
- PR_STANDARDS.md - چک‌لیست درخواست Pull و موارد بررسی
- COMMIT_MESSAGE_STANDARDS.md - فرمت و کنوانسیون‌های پیام Commit
- MERGE_STRATEGY.md - چه زمانی Squash، Rebase یا Merge کنید

### عملیات
- DEPLOYMENT_CHECKLIST.md - روال‌های استقرار تولید
- INCIDENT_RESPONSE.md - چگونگی مدیریت قطع‌ها و مسائل
- MONITORING.md - استانداردهای ثبت، معیار و هشدار
- SCALING_GUIDE.md - مقیاس‌بندی افقی و تنظیم کارایی

### راه‌اندازی توسعه
- برای راهنمایی توسعه محلی مراجعه کنید به [../setup/](../setup/)

## پیکربندی
- تمام راهنمایی‌ها DOCUMENTATION_STANDARD.md را به عنوان منبع اصلی ارجاع می‌دهند
- پیکربندی سبک کد: `.editorconfig`، `.eslintrc`، `.netanalyzers` در هر سرویس
- فایل‌های AGENTS.md شامل قوانین رفتار عامل AI برای این پروژه است

## اجرا

### قبل از نوشتن کد:
1. [CODE_STYLE.md](./CODE_STYLE.md) را مرور کنید
2. [ARCHITECTURE_PRINCIPLES.md](./ARCHITECTURE_PRINCIPLES.md) را مرور کنید
3. [TESTING_STANDARDS.md](./TESTING_STANDARDS.md) را مرور کنید

### قبل از انجام Commit:
1. [GIT_WORKFLOW.md](./GIT_WORKFLOW.md) را دنبال کنید
2. [COMMIT_MESSAGE_STANDARDS.md](./COMMIT_MESSAGE_STANDARDS.md) را دنبال کنید

### قبل از ارسال PR:
1. از چک‌لیست [PR_STANDARDS.md](./PR_STANDARDS.md) استفاده کنید
2. بر اساس [DOCUMENTATION_STANDARD.md](../standards/DOCUMENTATION_STANDARD.md) مستندات به‌روز شوند

### برای استقرار:
1. [DEPLOYMENT_CHECKLIST.md](./DEPLOYMENT_CHECKLIST.md) را دنبال کنید
2. در Slack بر اساس [INCIDENT_RESPONSE.md](./INCIDENT_RESPONSE.md) مطلع کنید

## تایید
- سبک کد: Linters را اجرا کنید (eslint، roslyn analyzers، dotnet format)
- مستندات: `scripts/docs/audit.sh` را اجرا کنید
- Git: `git log` برای تأیید فرمت پیام Commit
- PR: بر اساس [PR_STANDARDS.md](./PR_STANDARDS.md) بررسی کنید

## عیب‌یابی
- **Linter ناموفق؟** [CODE_STYLE.md](./CODE_STYLE.md) را برای قوانین مرور کنید
- **تایید مستندات ناموفق؟** [DOCUMENTATION_STANDARD.md](../standards/DOCUMENTATION_STANDARD.md) را مرور کنید
- **PR در بررسی گیر کردی؟** [PR_STANDARDS.md](./PR_STANDARDS.md) را بررسی کنید
- **تعارضات Merge؟** [GIT_WORKFLOW.md](./GIT_WORKFLOW.md) را ببینید

## سیاق تغییرات
- 2026-04-12: دایرکتوری راهنمایی با ساختار جایگزین ایجاد شد

## مالکیت
- Platform Engineering
- رهبران تیم سرویس
- DevOps / SRE (برای راهنمایی عملی)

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