[English](./TESTING_STANDARDS.md)

# Testing Standards (فارسی)

Last Updated: 2026-04-12
Owner: Platform Engineering
Status: Active
Version: 1.0.0

## Purpose
این سند استاندارد پایه تست برای لایه‌های بک‌اند، فرانت‌اند و یکپارچه‌سازی را تعریف می‌کند.

## Scope
- انتظارات پایه تست واحد، یکپارچه و E2E
- quality gateهای CI
- اصول پوشش تست و پایداری

## Prerequisites
- دسترسی به دستورات تست مخزن و jobهای CI

## Configuration
- ایندکس مرتبط: [README.fa.md](./README.fa.md)
- راهنماهای تست: [../testing/README.fa.md](../testing/README.fa.md)

## Run
این سند را به‌عنوان استاندارد پیش‌فرض در نوشتن تست و review PR اعمال کنید.

## Validation
- تست‌ها در محیط محلی و CI پاس باشند.
- مسیرهای بحرانی پوشش خودکار داشته باشند.

## Troubleshooting
در flaky test وابستگی‌های async را ایزوله و fixtureها را پایدار کنید.

## Change Log
- 2026-04-12: نسخه اولیه استاندارد تست ایجاد شد.

## Ownership
- Platform Engineering
- QA Team

## Run / Usage

راهنمای اجرا و نحوه استفاده.
## Validation / Verification

فرآیند اعتبارسنجی و تصدیق.