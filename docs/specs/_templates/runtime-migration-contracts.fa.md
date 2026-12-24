[English](./runtime-migration-contracts.md) | [فارسی](./runtime-migration-contracts.fa.md)

# قالب Contracts برای Runtime Migration


## Local Audit Contract
- `appsettings.json` بررسی شده:
- `.env` واقعی بررسی شده:
- `docker-compose.yml` بررسی شده:
- `Program.cs` بررسی شده:
- option classها بررسی شده:
- keyهای local بلااستفاده/duplicate حذف شده:

## Classification Contract
- keyهای config تحت مدیریت Consul:
- keyهای secret تحت مدیریت Vault:
- آیتم‌های discovery تحت مدیریت Consul:
- keyهای discovery consumer تحت مدیریت Consul (`ServiceDiscovery:Services:*`):
- keyهای local که فقط برای bootstrap نگه داشته می‌شوند:

## Naming Contract
- prefix مربوط به Consul:
- نمونه keyهای نسبی Consul:
- نمونه keyهای discovery consumer در Consul:
  - `service-discovery/services/<dependency>/service-name`
  - `service-discovery/services/<dependency>/service-names`
  - `service-discovery/services/<dependency>/scheme`
- path مربوط به secretها در Vault:
- نمونه keyهای Vault:
- نام سرویس discovery / health path:

## Execution Order Contract
- cleanup محلی قبل از provisioning متمرکز کامل شده است:
- keyهای Consul، secretهای Vault و registration مربوط به discovery قبل از هر تغییر CI/CD ایجاد/به‌روزرسانی شده‌اند:
- keyهای discovery consumer نیز قبل از هر تغییر CI/CD در Consul ایجاد/به‌روزرسانی شده‌اند:
- قبل از هر تغییر CI/CD، خوانایی providerها و سلامت discovery verify شده است:
- تا زمان موفقیت provisioning و verify خوانایی/سلامت، تغییرات CI/CD بلوکه هستند:

## Bootstrap Order Contract
- sourceهای پایه config قبل از `AddConfigLoaderExtension(...)` اضافه می‌شوند:
- `AddConfigLoaderExtension(...)` قبل از options binding اجرا می‌شود:
- `AddConfigLoaderExtension(...)` قبل از registrationهای وابسته به config اجرا می‌شود:
- سرویس‌ها/extensionهای وابسته به مقادیر متمرکز:

## Failure Handling Contract
- رفتار missing config الزامی:
- رفتار missing secret الزامی:
- رفتار خطاهای `401/403`:
- رفتار path/mount/prefix نامعتبر:
- رفتار failure در registration discovery:
- مسیرهای shared logging/error handling مورد استفاده:

## Verification Contract
- دسترسی providerها با runtime credential/token واقعی verify شده:
- keyهای inject شده در `IConfiguration` verify شده:
- registration discovery در Consul verify شده:
- keyهای discovery consumer در Consul verify شده:
- endpointهای smoke test:

<!-- CHANGE_GOVERNANCE_SPEC_2026_02_17 -->
## Change Governance Requirements

- برای هر تغییر، ارزیابی version bump الزامی است.
- اگر رفتار runtime/deployment تغییر کند، در صورت نیاز main environment version key و project version metadata باید به‌روزرسانی شوند.
- وقتی قرارداد/رفتار/validation/error handling تغییر می‌کند، spec و implementation باید هم‌زمان به‌روزرسانی شوند.
- کیفیت implementation باید این موارد را حفظ کند:
  - Clean Code
  - Clean Architecture boundaries
  - CQRS + Vertical Slice compatibility

## Purpose

هدف اصلی و کاربرد این بخش یا ماژول.
## Scope

محدوده و بازه تاثیر این بخش.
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
