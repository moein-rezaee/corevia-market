[English](./CI_TESTING_PIPELINE.md)

# CI TESTING PIPELINE (فارسی)

Last Updated: 2026-04-24
Owner: QA and Platform Engineering
Status: Active
Version: 1.0.5

## Purpose
این سند راهنمای سطح مخزن برای CI TESTING PIPELINE را ارائه می‌کند.

## Scope
- راهنمای استراتژی و پیاده‌سازی تست
- انتظارات اعتبارسنجی در CI/CD
- هم‌ترازی با رفتار سرویس‌ها

## Prerequisites
- نصب بودن فریم‌ورک‌های تست مرتبط
- دسترسی به دستورات تست سرویس/فرانت‌اند

## Configuration
- ایندکس والد: [README.fa.md](./README.fa.md)
- استاندارد سراسری: [../standards/DOCUMENTATION_STANDARD.fa.md](../standards/DOCUMENTATION_STANDARD.fa.md)

## Run / Usage
1. هنگام افزودن یا تغییر تست از این راهنما استفاده کنید.
2. قبل از commit تست‌ها را محلی اجرا کنید.
3. تست‌ها و specs را همگام نگه دارید.

## CI Governance Flow
1. stage `validate` قبل از build اجرا می‌شود و change policy و docs audit را enforce می‌کند.
2. stage `docs` فقط منبع Markdown تغییرکرده را با کنترل‌های governance بررسی می‌کند.
   این stage generator، dependency یا build سایت نصب نمی‌کند و چیزی publish نمی‌کند.
3. stage `merge-check` موفق بودن gateهای merge request را تایید می‌کند.
4. pipeline مربوط به merge request بعد از stageهای حاکمیتی متوقف می‌شود و jobهای build/deploy سرویس‌ها را اجرا نمی‌کند.
5. push مستقیم به `develop` فقط بعد از موفقیت gateهای حاکمیتی وارد stageهای `build` و `deploy` می‌شود.
6. pushهای backend-only روی `develop` باید بدون job انتشار مستندات هم pipeline معتبر بسازند.
7. وقتی فایل‌های workflow مربوط به GitLab در ریشه تغییر می‌کنند، build jobهای سرویس‌های impacted روی `develop` می‌توانند دوباره materialize شوند تا بعد از fix شدن ruleهای CI، image تازه سرویس‌ها همچنان ساخته شود.
8. کنترل‌های governance مستندات باید مستقل از jobهای build/deploy سرویس‌ها باقی بمانند.
9. کنترل‌های مستندات در merge request blocking هستند؛ هیچ وابستگی به انتشار مستندات نباید build سرویس‌های impacted را متوقف کند.

## Required Gates
- pipelineهای `merge_request_event` باید برای merge validation وجود داشته باشند.
- نبود version bump لازم برای سرویس یا shared extension باید pipeline را fail کند.
- نبود docs/spec updates لازم باید pipeline را fail کند.
- failure در governance stage باید از اجرای build/deploy بعدی جلوگیری کند.
- `infrastructure/` و `../corevia-nikplus-ui/` باید CI/CD مستقل خودشان را داشته باشند و داخل pipeline ریشه validate نشوند.

## Validation / Verification
- نتایج تست پایدار و قابل تکرار باشند.
- CI برای ماژول‌های تغییر یافته پاس باشد.

## Troubleshooting
- برای خطاهای متناوب، الگوی flaky و لاگ‌ها را بررسی کنید.
- با تغییر قراردادها، fixture/mock را به‌روزرسانی کنید.

## Change Log
- 2026-04-24: job ساخت ابزار سایت مستندات ریشه مقاوم شد؛ `.npmrc` صریح Nexus می‌نویسد، `always-auth` سراسری را فعال می‌کند و اگر `npm ci` به‌خاطر ناهماهنگی موقت lockfile ریشه fail شود با `npm install` ادامه می‌دهد تا pipelineهای مستقیم `develop` قبل از build سرویس‌های متاثر در stage docs متوقف نشوند.
- 2026-04-24: اعتبارسنجی docs ریشه در merge request همچنان blocking ماند، اما روی pushهای مستقیم `develop` غیرمسدودکننده شد تا build image سرویس‌ها با lag موقت mirror وابستگی‌های docs ریشه متوقف نشود.
- 2026-04-24: push مستقیم روی `develop` که فایل‌های workflow ریشه GitLab را تغییر می‌دهد، حالا می‌تواند build jobهای `order-service` و `invoice-service` را دوباره materialize کند تا fixهای CI همچنان image سرویس‌های متاثر را rebuild کنند.
- 2026-04-23: ruleهای job دیپلوی docs ریشه با همان فیلترهای change مربوط به job build داکیومنت هماهنگ شد تا pushهای backend-only روی `develop` به‌خاطر `needs` نامعتبر در مرحله ساخت pipeline fail نشوند.
- 2026-04-22: مرحله نصب وابستگی در اعتبارسنجی docs ریشه به رجیستری npm داخلی Nexus وصل شد تا CI روی resolve بیرونی npm hang نکند.
- 2026-04-22: برای سایت docs ریشه در زمان deploy منطق retry روی HTTP check اضافه شد تا تاخیر کوتاه startup باعث failure کاذب deploymentهای سالم نشود.
- 2026-04-22: shim مربوط به bundler در ابزار سایت مستندات ریشه طوری harden شد که layoutهای hoisted/local dependency باعث fail شدن build نشوند و stage `deploy` هم در include ریشه به‌صورت صریح تعریف شد.
- 2026-04-22: job ساخت docs ریشه فقط به merge requestهایی محدود شد که واقعاً ورودی‌های سایت docs را تغییر می‌دهند تا اعتبارسنجی mergeهای معمول backend منتظر نصب‌های غیرضروری ابزار سایت مستندات نماند.
- 2026-04-21: اضافه شدن shim سازگاری bundler برای ابزار سایت مستندات و خارج شدن markdownهای عملیاتیِ غیرسایتی از build مستندات ریشه.
- 2026-04-18: محدود شدن راهنمای CI ریشه به governance مربوط به monorepo و حذف gateهای docs مربوط به infrastructure/frontend از pipeline ریشه.
- 2026-04-18: اضافه شدن جریان حاکمیتی CI برای merge request و gateهای اجباری قبل از build.
- 2026-04-12: نسخه اولیه راهنمای تست ایجاد شد.

## Ownership
- QA Team
- Platform Engineering
