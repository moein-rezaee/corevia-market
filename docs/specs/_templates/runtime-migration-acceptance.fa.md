[English](./runtime-migration-acceptance.md) | [فارسی](./runtime-migration-acceptance.fa.md)

# قالب Acceptance برای Runtime Migration


## Scenario 1: Local Audit And Cleanup
- Given:
- When:
- Then:

## Scenario 2: Centralized Config And Secrets
- Given:
- When:
- Then:

## Scenario 3: Discovery And Bootstrap
- Given:
- When:
- Then:

## Negative Scenarios
- نبود config الزامی:
- نبود secret الزامی:
- خطای `401/403` provider:
- path/mount/prefix نامعتبر:
- failure در registration discovery:
- violation در bootstrap order:

## Observability
- لاگ‌های الزامی از shared `Logging`:
- مسیر خطا/شکل exception الزامی از shared `ErrorHandling`:
- پیام‌های human-readable موردنیاز برای اپراتور:

## Final Review Gate
- فایل‌های local بعد از migration cleanup شده‌اند:
- runtime token/credentialهای واقعی validate شده‌اند:
- inject شدن در `IConfiguration` validate شده است:
- حداقل یک endpoint وابسته به config/secret smoke test را پاس کرده:
- registration discovery و health endpoint validate شده‌اند:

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