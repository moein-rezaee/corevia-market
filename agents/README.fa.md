[English](./README.md)

# Agents

## Purpose

تعریف و نگهداری Agents یا موجودیت‌های خودمختار که به کار‌های مستندات، تحلیل کد، و استقرار کمک می‌کنند.

## Scope

شامل:
- تعریف Agent (نقش، دامنه، توانایی‌ها)
- Activation patterns
- Integration rules

شامل نیست:
- Orchestration engine implementation
- Agent-specific tooling (برای آن سرویس مربوط را ببینید)

## Prerequisites

- دانش از governance structure
- آشنایی با AGENTS.md و documentation standard

## Configuration

هر Agent باید:
1. یک `.md` یا `.fa.md` فایل تعریف شود
2. در این README ثبت شود
3. Rules خود را تعریف کند

- سیاست ریشه: [AGENTS.md](../AGENTS.md)
- سیاست سراسری مستندات: [docs/AGENTS.md](../docs/AGENTS.md)
- سیاست زیرساخت: [infrastructure/AGENTS.md](../corevia-legacy/AGENTS.md)
- سیاست فرانت‌اند: [../corevia-nikplus-ui/AGENTS.md](.../corevia-nikplus-ui/AGENTS.md)
- سیاست کتابخانه‌های اشتراکی: [shared/AGENTS.md](../shared/AGENTS.md)

## Run

Agents در حالت خودکار یا دستی فعال می‌شوند:

```bash
# نمونه: اجرای Doc Agent
invite doc-agent "حسابرسی repository"
```

## Validation

هر Agent باید:
- خروجی‌های معینی تولید کند
- مطابق قوانین governance دستور العمل دهد
- تغییرات به‌صورت reviewable باشند

## Troubleshooting

اگر Agent به‌درستی کار نمی‌کند:
1. آن Agent کی rules را بررسی کنید
2. تمام prerequisites را تصدیق کنید
3. Audit logs را بررسی کنید

## Change Log

- 2026-04-12: ایجاد اولیه agents directory

## Ownership

**Owners:** Architecture & Platform Team  
**Contact:** #agents Slack

## Run / Usage

راهنمای اجرا و نحوه استفاده.
## Validation / Verification

فرآیند اعتبارسنجی و تصدیق.