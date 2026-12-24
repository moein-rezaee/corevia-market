[English](./contracts.md) | [فارسی](./contracts.fa.md)

# قراردادهای مهاجرت Runtime در OTPService

## قرارداد Push مکمل OTP
- OTP برای هر درخواست معتبر همچنان با SMS ارسال می‌شود.
- درخواست SMS، `pushPhoneNumber` را نیز به NotificationService می‌دهد تا در صورت وجود subscription قبلاً تأییدشده، Push مکمل ارسال شود.
- نبود یا خطای Push نباید پاسخ SMS را تغییر دهد یا وجود حساب را افشا کند.
- درخواست ارسال OTP برای هر شماره نرمال‌شده تا ۶۰ ثانیه rate limit دارد و خطای `otp_rate_limited` برمی‌گرداند.

## قرارداد تحویل Notification
- `POST /v1/api/Otp/Send` کد رمزنگاری‌شده OTP را ذخیره می‌کند و پس از پذیرفته‌شدن notification در صف محدود داخل فرایند پاسخ می‌دهد.
- ظرفیت صف ۲۵۶ پیام و تعداد workerهای پس‌زمینه چهار مورد است؛ مسیر درخواست منتظر latency مربوط به Farapayamak/provider نمی‌ماند.
- پذیرفته‌شدن در صف فقط به معنی پذیرش برای dispatch است و ادعا نمی‌کند پیامک همین حالا به گوشی رسیده است.
- پر یا بسته بودن صف با وضعیت `503` و خطای `otp_notification_queue_unavailable` برمی‌گردد و کد/cooldown تازه ساخته‌شده حذف می‌شود تا caller بتواند دوباره تلاش کند.
- خطاهای provider توسط worker در لاگ ثبت می‌شوند، بدون افشای شماره موبایل یا مقدار OTP. پیام‌های صف در حافظه هستند و پس از restart فرایند بازیابی نمی‌شوند.

## Local Audit Contract
- `appsettings.json` بررسی شد: بله (فقط `AllowedHosts`، `Cache`، `Otp`، `Swagger`)
- فایل واقعی `.env` بررسی شد: بله (کلیدهای bootstrap/runtime ممیزی شدند)
- `docker-compose.yml` بررسی شد: بله (env file و mount شدن artifactها تایید شد)
- `Program.cs` بررسی شد: بله (ترتیب bootstrap هم‌راستا شد)
- option classها بررسی شدند: بله (`OtpOptions`)
- کلیدهای محلی unused/duplicate حذف شدند: بله (secretهای هاردکد از `.env` حذف شد)

## Classification Contract
- کلیدهای config تحت مدیریت Consul:
	- `otp/code-length`
	- `otp/expiry-minutes`
	- `otp/notification-template-key`
	- `cache/default-provider`
	- `swagger/enabled`
	- `swagger/documents/0/{name,title,version,description}`
	- `swagger/security/enable-bearer`
	- `swagger/ui/{enable,route-prefix,expose-in-production,display-request-duration,enable-filter,default-models-expand-depth}`
- کلیدهای secret تحت مدیریت Vault:
	- `JWT_SECRET`
	- `CACHE_ENCRYPTION_KEY`
	- `REDIS_HOST`
	- `REDIS_PORT`
	- `REDIS_USERNAME`
	- `REDIS_PASSWORD`
- آیتم‌های discovery تحت مدیریت Consul:
	- registration سرویس: `otp-service`
	- health path: `/health`
	- metadata پورت سرویس: `5254`
	- پیکربندی consumer discovery برای وابستگی Notification:
		- `service-discovery/services/notification/service-name`
		- `service-discovery/services/notification/service-names`
		- `service-discovery/services/notification/scheme`
- کلیدهای bootstrap-only که محلی باقی می‌مانند:
	- `CONSUL_HTTP_ADDR`
	- `CONSUL_HTTP_TOKEN`
	- `CONFIG_CENTER_PREFIX`
	- `VAULT_ADDR`
	- `VAULT_TOKEN`
	- `SECRET_STORE_PATH`
	- `OTP_APP_VERSION`
	- `NOTIFICATION_BASE_URL`

## قرارداد Fallback برای Discovery Consumer
- OTPService باید endpoint مربوط به وابستگی Notification را در حالت اصلی از `ServiceDiscovery:Services:Notification` resolve کند.
- اگر provider discovery در دسترس نبود یا endpoint سالم پیدا نشد، سرویس باید به `NOTIFICATION_BASE_URL` از `IConfiguration` (env لودشده) fallback کند.
- failure در discovery باید با warning قابل مشاهده log شود و در صورت وجود کلید fallback، نباید startup پایه سرویس را متوقف کند.

## Naming Contract
- Consul prefix:
	- `nikplus/online-shop/prd/otp-service`
- نمونه کلیدهای relative در Consul:
	- `otp/code-length`
	- `otp/expiry-minutes`
	- `cache/default-provider`
- مسیر secret در Vault:
	- `nikplus/online-shop/prd/otp-service`
- نمونه کلیدهای Vault:
	- `JWT_SECRET`
	- `CACHE_ENCRYPTION_KEY`
	- `REDIS_PASSWORD`
- Discovery service name / health path:
	- `otp-service` / `/health`
- شناسه سرویس / شناسه check در discovery:
	- `nikplus-prd-online-shop-otp-service-5254`
	- `service:nikplus-prd-online-shop-otp-service-5254`

## Execution Order Contract
- cleanup محلی قبل از provisioning متمرکز کامل شده است:
	- بله. secretهای هاردکد runtime قبل از write به providerهای متمرکز از `.env` حذف شدند.
- keyهای Consul، secretهای Vault و registration مربوط به discovery قبل از هر تغییر CI/CD ایجاد/به‌روزرسانی شده‌اند:
	- بله. وضعیت متمرکز OTP در Consul/Vault/discovery provision شده است.
- قبل از هر تغییر CI/CD، خوانایی providerها و سلامت discovery verify شده است:
	- بله. خواندن Consul/Vault و وضعیت check مربوط به discovery در runtime validate شده است.
- تا زمان موفقیت provisioning و verify خوانایی/سلامت، تغییرات CI/CD بلوکه هستند:
	- الزامی و مطابق governance/checklist enforce می‌شود.

## Bootstrap Order Contract
- منابع پایه config قبل از `AddConfigLoaderExtension(...)` اضافه می‌شوند: بله (`appsettings.json` + environment variables)
- `AddConfigLoaderExtension(...)` قبل از options binding اجرا می‌شود: بله
- `AddConfigLoaderExtension(...)` قبل از registrationهای وابسته به config اجرا می‌شود: بله
- سرویس‌ها/extensionهای وابسته به مقادیر متمرکز:
	- `AddJwtSecurityExtension(...)`
	- `AddCacheExtension(...)`
	- `Configure<OtpOptions>(...)`
	- تعیین `BaseAddress` در `NotificationHttpClient`

## Failure Handling Contract
- رفتار در نبود config ضروری:
	- startup/deploy در صورت نبود مقادیر runtime ضروری رد می‌شود
- رفتار در نبود secret ضروری:
	- در صورت نبود `JWT_SECRET`، startup در Jwt extension fail می‌شود
- رفتار در `401/403` provider access:
	- policy/token runtime باید اصلاح شود؛ بدون read access مهاجرت معتبر نیست
- رفتار در path/mount/prefix نامعتبر:
	- باید مقادیر `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH` اصلاح شوند
- رفتار در failure مربوط به discovery registration:
	- مهاجرت تا زمان سالم بودن registration و check مسیر `/health` کامل نیست
- مسیرهای logging/error-handling مشترک:
	- `Logging` و `ErrorHandling` در pipeline سرویس فعال هستند

## Verification Contract
- قابلیت خواندن providerها با token/credential واقعی تایید شد: در deploy pipeline با OTP variableهای اجباری enforce می‌شود
- تزریق کلیدها در `IConfiguration` تایید شد: با ترتیب startup و registration extensionها
- discovery registration در Consul تایید شد: گیت عملیاتی اجباری پایان migration
- keyهای discovery consumer در Consul تایید شدند:
	- `service-discovery/services/notification/service-name = nikplus-prd-online-shop-notification-service-5260`
	- `service-discovery/services/notification/service-names = nikplus-prd-online-shop-notification-service-5260,notification-service`
	- `service-discovery/services/notification/scheme = http`
- endpointهای smoke test:
	- `/health`
	- `GET /swagger/index.html` (وابسته به کلیدهای متمرکز `Swagger:*`)
	- `POST /v1/api/Otp/Send` (وابسته به cache + notification base URL؛ برای جلوگیری از ارسال ناخواسته SMS نیازمند recipient امن و تاییدشده است)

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
