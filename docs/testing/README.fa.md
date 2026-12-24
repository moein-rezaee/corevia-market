[English](./README.md)

# مستندات تست

آخرین به‌روزرسانی: 2026-04-12
مالک: QA و Platform Engineering
وضعیت: فعال
نسخه: 1.0.0

## هدف
این دایرکتوری شامل استراتژی‌های تست، راهنمایی و استانداردها برای پروژه OnlineShop است.

## محدوده
- چارچوب‌های تست واحد و الگوها
- راه‌اندازی تست یکپارچه‌سازی
- تست آخر تا آخر (E2E)
- تست کارایی و بار
- استراتژی‌های داده تست و Seeding
- خط لوله تست CI/CD

## پیش‌نیازها
- آشنایی با مفاهیم تست (واحد، یکپارچه، E2E)
- درک معماری پروژه
- دسترسی به محیط‌های تست
- آگاهی از چارچوب‌های تست (xUnit برای C#، Jest/Vitest برای TypeScript)

## محتویات

### راهنمایی تست بر اساس لایه
- [UNIT_TESTING.md](./UNIT_TESTING.md) - الگوها و نمونه‌های تست واحد
- [INTEGRATION_TESTING.md](./INTEGRATION_TESTING.md) - راه‌اندازی تست یکپارچه و بهترین شیوه‌ها
- [E2E_TESTING.md](./E2E_TESTING.md) - تست آخر تا آخر با Cypress/Playwright
- [PERFORMANCE_TESTING.md](./PERFORMANCE_TESTING.md) - تست بار و مقایسه‌های کارایی

### تست بک‌اند
- [BACKEND_TEST_SETUP.md](./BACKEND_TEST_SETUP.md) - چارچوب‌های تست C# و کنوانسیون‌ها
- [MOCKING_STRATEGIES.md](./MOCKING_STRATEGIES.md) - تست واحد و یکپارچه Mocking
- [DATABASE_TESTING.md](./DATABASE_TESTING.md) - Seeding و Fixtures پایگاه داده
- [INTEGRATION_EVENTS_TESTING.md](./INTEGRATION_EVENTS_TESTING.md) - تست جریان‌های رویداد ناهمگام

### تست فرانت‌اند
- [FRONTEND_TEST_SETUP.md](./FRONTEND_TEST_SETUP.md) - تست Vue 3 / Nuxt 3
- [COMPONENT_TESTING.md](./COMPONENT_TESTING.md) - تست واحد و Snapshot Vue
- [VITEST_SETUP.md](./VITEST_SETUP.md) - پیکربندی و استفاده Vitest
- [E2E_FRONTEND.md](./E2E_FRONTEND.md) - E2E فرانت‌اند با Cypress/Playwright

### داده‌های تست و Seeding
- [TEST_DATA_STRATEGY.md](./TEST_DATA_STRATEGY.md) - مدیریت داده‌های تست
- [DATABASE_SEEDING.md](./DATABASE_SEEDING.md) - Seeding و Fixtures
- [MOCK_SERVICES.md](./MOCK_SERVICES.md) - اجرای سرویس‌های Mock برای تست

### تست CI/CD
- [CI_TESTING_PIPELINE.md](./CI_TESTING_PIPELINE.md) - مراحل تست GitLab CI
- [COVERAGE_REPORTING.md](./COVERAGE_REPORTING.md) - آستانه و گزارش‌های کوورج
- [TEST_ARTIFACT_MANAGEMENT.md](./TEST_ARTIFACT_MANAGEMENT.md) - ذخیره و بازیابی نتایج تست

## پیکربندی
- پروژه‌های تست بک‌اند: `<Service>.Tests.csproj`، `<Service>.IntegrationTests.csproj`
- پیکربندی تست فرانت‌اند: `vitest.config.ts`، `cypress.config.ts` در `../corevia-nikplus-ui/`
- داده‌های تست: `test-data/` یا `fixtures/` در هر سرویس
- پیکربندی CI: `.gitlab-ci.yml` با مراحل تست

## اجرا

### اجرای تست‌ها محلی:
1. **بک‌اند (C#):**
   ```bash
   dotnet test <Service>.Tests.csproj
   dotnet test <Service>.IntegrationTests.csproj
   ```

2. **فرانت‌اند (TypeScript/Vue):**
   ```bash
   cd ../corevia-nikplus-ui
   npm run test
   npm run test:e2e
   ```

### قبل از انجام Commit:
- اطمینان حاصل کنید که تمام تست‌های محلی موفق هستند
- فرجه کوورج را برای آستانه حداقل بررسی کنید
- مراجعه کنید به [TESTING_STANDARDS.md](../guidelines/TESTING_STANDARDS.md)

### در CI/CD:
- تمام تست‌ها به‌طور خودکار در PR اجرا می‌شوند
- گزارش‌های کوورج تولید و نظر شامل می‌شند
- تست‌های ناموفق Merge را مسدود می‌کنند

## تایید
- تمام تغییرات سرویس باید تست واحد داشته باشند
- نقاط یکپارچه‌سازی باید تست یکپارچه داشته باشند
- تغییرات مشروط به مشتری باید تست E2E داشته باشند
- آستانه کوورج: حداقل 70٪ (برای هر سرویس)
- اجرای تست‌ها: `scripts/test/run-all.sh` (در صورت دسترسی)

## عیب‌یابی
- **تست محلی ناموفق اما در CI موفق؟** متغیرهای محیط و داده‌های تست را بررسی کنید
- **Timeout در تست‌های یکپارچه؟** راه‌اندازی پایگاه داده و زمان Seeding را بررسی کنید
- **تست‌های E2E ناپایدار؟** الگوهای async/await و شرایط انتظار را بررسی کنید
- **کوورج پایین؟** مسیرهای کد تست نشده‌ای را بررسی کنید و تست‌ها اضافه کنید
- **شکست تست کارایی؟** [PERFORMANCE_TESTING.md](./PERFORMANCE_TESTING.md) را ببینید

## سیاق تغییرات
- 2026-04-12: دایرکتوری مستندات تست با ساختار جایگزین ایجاد شد

## مالکیت
- تیم QA
- Platform Engineering
- تیم‌های سرویس انفرادی (برای کوورج تست خود)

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