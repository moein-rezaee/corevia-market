[English](./runtime-migration-overview.md) | [فارسی](./runtime-migration-overview.fa.md)

# قالب Overview برای Runtime Migration


## Context
- سرویس:
- مالک migration:
- shared extensionهای مرتبط:
  - `ConfigCenterExtension`
  - `SecretStoreExtension`
  - `ConfigLoaderExtension`
  - `Logging`
  - `ErrorHandling`
- محیط‌های runtime/deployment مرتبط:

## Current State
- فایل‌های runtime محلی فعلی:
  - `appsettings.json`:
  - `.env` واقعی:
  - `docker-compose.yml`:
  - `Program.cs`:
- وضعیت متمرکز فعلی:
  - configهای Consul:
  - secretهای Vault:
  - service discovery در Consul:
- issue/riskهای runtime فعلی:

## Target State
- configهای غیرحساس که باید به Consul منتقل شوند:
- secretهایی که باید به Vault منتقل شوند:
- metadataهای service discovery/health که باید به Consul منتقل شوند:
- فایل‌های local که بعد از migration باقی می‌مانند:
- فایل‌ها/کلیدهای local که بعد از migration حذف می‌شوند:

## Scope
- In scope:
- Out of scope:

## Key Classification Summary
- keyهای Consul برای create/update:
- keyهای Vault برای create/update:
- registration/checkهای discovery برای create/update:
- keyهایی که باید از فایل‌های local حذف شوند:

## Risks
- mismatch در policy یا provider access:
- مشکل در bootstrap order:
- ریسک silent fallback:
- ریسک سازگاری deployment/runtime:

## Purpose

هدف اصلی و کاربرد این بخش یا ماژول.
## Prerequisites

پیش‌نیازهای لازم برای استفاده یا اجرای این بخش.
## Configuration

راهنمای تنظیمات و پیکربندی.
## Run / Usage

راهنمای اجرا و نحوه استفاده.
## Validation / Verification

فرآیند اعتبارسنجی و تصدیق.
## Troubleshooting

راهنمای حل مشکلات عام.
## Change Log

سابقه تغییرات و نسخه‌های این بخش.
## Ownership

مسئول و نگهداری.