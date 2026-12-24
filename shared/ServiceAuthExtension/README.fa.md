# ServiceAuthExtension (فارسی)

[English](./README.md) | [فارسی](./README.fa.md)

## Purpose

این نسخه فارسی بازبینی و یکپارچه‌سازی شده و به‌عنوان مرجع فارسی نگهداری می‌شود.

## Scope

- ارائه خلاصه فارسی از هدف و کاربرد سند
- ارجاع مستقیم به نسخه انگلیسی برای جزئیات کامل فنی

## Prerequisites

- آشنایی با ساختار مونو‌ریپو
- دسترسی به نسخه انگلیسی سند متناظر

## Configuration

- اصطلاحات و کلیدها مطابق قراردادهای پروژه حفظ می‌شوند.
- نام‌ها و قراردادهای فنی بدون تغییر در ترجمه نگه داشته می‌شوند.
- در EventAuth، مقدار `EventAuthAllowedSubject` با یکی از claimهای `sub` یا `client_id` از پاسخ introspect تطبیق داده می‌شود.
- در ServiceAuth، مقدار `TokenEndpoint` می‌تواند absolute از نوع `http/https` یا relative (مثل `/token`) باشد.
- اگر relative باشد، با `IdentityBaseUrl` ترکیب می‌شود و schemeهای absolute غیر HTTP (مثل `file://`) نامعتبر هستند.

## Run / Usage

- برای تصمیم‌گیری سریع از این نسخه فارسی استفاده کنید.
- برای جزئیات اجرایی کامل به نسخه انگلیسی لینک‌شده مراجعه کنید.

## Validation / Verification

- هم‌راستایی فارسی/انگلیسی باید در هر تغییر حفظ شود.
- صحت لینک زبان مقابل در هر دو فایل بررسی شود.

## Troubleshooting

- اگر محتوای فارسی ناقص بود، نسخه انگلیسی مرجع قطعی است.
- اختلاف محتوایی باید در همان تغییر اصلاح شود.
- اگر EventAuth مقدار `file:///introspect` را در log نشان داد، Identity discovery/base URL را تنظیم کنید یا نسخه‌ای را استفاده کنید که `/introspect` را نسبت به Identity resolve می‌کند.

## Change Log

- 2026-07-03: رفع resolve شدن endpoint نسبی `/introspect` در EventAuth روی macOS.
- 2026-04-08: حذف محتوای mirror انگلیسی از فایل فارسی و استانداردسازی ساختار فارسی.

## Ownership

- Platform Engineering
