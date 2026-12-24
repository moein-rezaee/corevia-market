[English](./acceptance.md) | [فارسی](./acceptance.fa.md)

# معیار پذیرش مهاجرت Runtime در OTPService

## سناریوهای Push مکمل
- OTP کانال اصلی SMS را حفظ می‌کند و در صورت وجود subscription شماره موبایل تأییدشده، Push مکمل می‌فرستد.
- خطای Push نباید باعث شکست SMS یا افشای وجود حساب شود.

## Scenario 1: Local Audit And Cleanup
- Given:
	- `OTPService.Api/appsettings.json`، فایل واقعی `.env`، `docker-compose.yml`، `Program.cs` و `OtpOptions` ممیزی شده‌اند
- When:
	- کلیدهای محلی unused/duplicate حذف شوند و فقط مقادیر ایمن bootstrap باقی بمانند
- Then:
	- هیچ secret هاردکدشده runtime در `.env` باقی نماند
	- appsettings فقط شامل defaults غیرحساس باشد

## Scenario 2: Centralized Config And Secrets
- Given:
	- Consul prefix و Vault path برای `otp-service` تعریف شده باشد
- When:
	- سرویس با `CONSUL_*`، `VAULT_*`، `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH` معتبر بالا بیاید
- Then:
	- optionهای OTP و defaultهای cache از مسیر config متمرکز resolve شوند
	- secretهای JWT/cache از Vault resolve شوند

## Scenario 3: Discovery And Bootstrap
- Given:
	- registration سرویس `otp-service` در Consul موجود باشد
- When:
	- سرویس بالا بیاید و endpoint مسیر `/health` پایدار باشد
- Then:
	- discovery entry سالم و قابل route باشد
	- ترتیب bootstrap برابر بماند با `base sources -> AddConfigLoaderExtension(...) -> options/dependent registrations`

## Scenario 4: Fallback برای Discovery وابستگی Notification
- Given:
	- `ServiceDiscovery:Services:Notification` پیکربندی شده و `NOTIFICATION_BASE_URL` در environment موجود است
- When:
	- provider مربوط به discovery در دسترس نیست یا endpoint سالم Notification برنمی‌گرداند
- Then:
	- OTPService برای تماس‌های Notification از fallback با `NOTIFICATION_BASE_URL` استفاده می‌کند
	- سرویس عملیاتی می‌ماند و warning مربوط به fallback در لاگ ثبت می‌شود

## سناریو ۵: تحویل غیرهمزمان Notification
- با فرض اینکه:
	- شماره موبایل نرمال و معتبر به `POST /v1/api/Otp/Send` ارسال شده است
- وقتی:
	- کد رمزنگاری‌شده ذخیره و پیام در صف notification پذیرفته شود
- آنگاه:
	- endpoint بدون انتظار برای provider پیامک پاسخ دهد
	- caller پاسخ موفق دریافت و بلافاصله مرحله ورود کد را نمایش دهد
	- worker پس‌زمینه پیامک را ارسال و خطاهای provider را در لاگ سرویس ثبت کند

## سناریو ۶: فشار صف
- با فرض اینکه:
	- صف محدود notification نتواند پیام جدید را بپذیرد
- وقتی:
	- ارسال OTP معتبر انجام شود
- آنگاه:
	- API وضعیت `503` با خطای `otp_notification_queue_unavailable` برگرداند
	- کد و cooldown تازه ساخته‌شده حذف شوند تا retry با state قدیمی مسدود نشود

## Negative Scenarios
- Missing required config:
	- در صورت نبود متغیرهای bootstrap اجباری، startup/deploy رد می‌شود
- Missing required secret:
	- در نبود `JWT_SECRET`، startup fail می‌شود
- Provider `401/403`:
	- تا اصلاح token/policy، مهاجرت بلوکه است
- Invalid path/mount/prefix:
	- تا اصلاح مقادیر Consul/Vault path/prefix، مهاجرت بلوکه است
- Discovery registration failure:
	- تا هم‌راستایی registration و health check، مهاجرت کامل نیست
- Bootstrap order violation:
	- اگر `AddConfigLoaderExtension(...)` بعد از options binding اجرا شود، مهاجرت مردود است

## Observability
- لاگ‌های موردنیاز از `Logging`:
	- لاگ startup و request-level برای تشخیص اپراتوری موجود باشد
- مسیر خطای موردنیاز از `ErrorHandling`:
	- خطاهای API از middleware مشترک عبور داده شوند
- پیام‌های human-readable موردنیاز:
	- خطاهای deploy/runtime نام متغیر/مسیر مشکل‌دار را بدون افشای secret مشخص کنند

## Final Review Gate
- Local files cleaned after migration: بله
- Real runtime tokens/credentials validated: بله (با شواهد سرور در 2026-04-13 UTC)
- `IConfiguration` injection validated: بله (با ترتیب startup و readهای واقعی runtime)
- At least one config/secret-dependent endpoint passes smoke test: بله (`GET /swagger/index.html` در 2026-04-13 UTC)
- Discovery registration and health endpoint validated: بله

## Checklist Validation (2026-04-13)
- منبع checklist:
	- `docs/RUNTIME_MIGRATION_CHECKLIST.md`
- گام‌های 5 تا 7 (provisioning متمرکز):
	- برای `nikplus/online-shop/prd/otp-service` در محیط runtime تکمیل شد (Consul + Vault + discovery registration)
- گام 8 (خوانایی providerها/سلامت discovery):
	- با credentialهای runtime انجام شد؛ وضعیت check مربوط به discovery به passing رسید
- به‌روزرسانی شواهد runtime:
	- نسخه runtime مستقر از روی endpoint ریشه: `2.0.4`
	- خواندن Vault از `kv/data/nikplus/online-shop/prd/otp-service` کد `200` برگرداند
	- خواندن Consul KV کلیدهای متمرکز OTP را از `nikplus/online-shop/prd/otp-service` برگرداند
	- keyهای discovery consumer مربوط به Notification در Consul برای prefix سرویس OTP اضافه و با read-back تایید شدند
	- smoke test مربوط به Swagger از `http://localhost:5254/swagger/index.html` کد `200` برگرداند
	- registration مربوط به discovery به `Service.ID = nikplus-prd-online-shop-otp-service-5254` نرمال شد
- گام 9 (عدم تغییر CI/CD قبل از provisioning):
	- قواعد governance برای enforce صریح این ترتیب به‌روزرسانی شد
- گیت عملیاتی باقی‌مانده:
	- اجرای smoke test واقعی OTP (`POST /v1/api/Otp/Send`) وقتی recipient امن و تاییدشده برای جلوگیری از ارسال ناخواسته SMS در دسترس باشد

## Last Updated
- 2026-04-13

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
