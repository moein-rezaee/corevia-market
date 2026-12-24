[English](./RUNTIME_MIGRATION_CHECKLIST.md) | [فارسی](./RUNTIME_MIGRATION_CHECKLIST.fa.md)

# چک‌لیست Runtime Migration برای NotificationService

## هدف
این سند وضعیت مهاجرت زمان اجرای NotificationService را بر اساس چک‌لیست استاندارد مخزن ثبت می‌کند و مشخص می‌کند چه چیزهایی به‌صورت محلی بررسی شده و چه چیزهایی به‌دلیل نداشتن دسترسی runtime هنوز blocked است.

## محدوده
- audit محلی runtime برای NotificationService
- طبقه‌بندی config/secret/discovery برای NotificationService
- بازبینی bootstrap و fail-fast validation در startup سرویس
- وضعیت verify مهاجرت برای NotificationService

## پیش‌نیازها
- دسترسی به سورس، compose، env و specهای NotificationService
- دسترسی به محیط واقعی Consul، Vault و Consul discovery برای verify نهایی عملیاتی

## پیکربندی
- سرویس: `NotificationService`
- فایل‌های runtime محلی بررسی‌شده:
  - `NotificationService/NotificationService.Api/appsettings.json`
  - `NotificationService/NotificationService.Api/.env`
  - `NotificationService/docker-compose.yml`
  - `NotificationService/NotificationService.Api/Program.cs`
  - `NotificationService.Application/Features/Notifications/Options/NotificationSmsOptions.cs`
- پیشوند Consul: `nikplus/online-shop/prd/notification-service`
- مسیر سکرت در Vault: `nikplus/online-shop/prd/notification-service`
- health endpoint: `/health`

## اجرا / استفاده
1. این چک‌لیست را همراه با [docs/RUNTIME_MIGRATION_CHECKLIST.fa.md](.../docs/RUNTIME_MIGRATION_CHECKLIST.fa.md) استفاده کنید.
2. هر بار که keyهای runtime، registrationهای provider یا wiring استقرار NotificationService تغییر کرد، audit محلی را دوباره اجرا کنید.
3. آیتم‌های blocked فقط باید از محیطی تکمیل شوند که با credential واقعی بتواند Consul، Vault و discovery را بخواند.

## اعتبارسنجی / بررسی
- `appsettings.json` بررسی شد:
  - `Sms:DefaultProvider`، `NotificationSms:Templates:Otp`، `PushNotification:*`، `Jwt:*` و `Swagger:*` فقط defaultهای غیرحساس یا metadata هستند.
- `.env` بررسی شد:
  - فقط مقادیر bootstrap این سرویس را نگه می‌دارد: `ASPNETCORE_ENVIRONMENT`، `NOTIFICATION_APP_VERSION`، `CONSUL_HTTP_ADDR`، `CONSUL_HTTP_TOKEN`، `CONFIG_CENTER_PREFIX`، `VAULT_ADDR`، `VAULT_TOKEN`، `SECRET_STORE_PATH`.
- `docker-compose.yml` بررسی شد:
  - فقط `appsettings.json` و `.env` را mount می‌کند، پورت `5260` را expose می‌کند و از `/health` برای health check کانتینر استفاده می‌کند.
- `Program.cs` بررسی شد:
  - sourceهای پایه config را اضافه می‌کند، قبل از bind شدن optionها `AddConfigLoaderExtension()` را صدا می‌زند و بعد سرویس‌های JWT/SMS/push را register می‌کند.
  - از `AddPushNotificationExtensionWithValidation(...)` استفاده می‌کند تا نبودن سکرت‌های push در startup متوقف شود.
- optionها بررسی شدند:
  - `NotificationSmsOptions` فقط به سکشن `NotificationSms` bind می‌شود.
- طبقه‌بندی keyهای runtime:
  - keyهای تحت مدیریت Consul:
    - `sms/default-provider`
    - `notification-sms/templates/otp`
    - `push-notification/default-provider`
    - `push-notification/default-icon`
    - `push-notification/default-badge`
    - `push-notification/default-ttl`
    - `jwt/issuer`
    - `jwt/audience`
    - `swagger/*`
  - keyهای تحت مدیریت Vault:
    - `JWT_SECRET`
    - `VAPID_SUBJECT`
    - `VAPID_PUBLIC_KEY`
    - `VAPID_PRIVATE_KEY`
    - `FARAPAYAMAK_USERNAME`
    - `FARAPAYAMAK_PASSWORD`
    - `FARAPAYAMAK_FROM`
    - `KAVENEGAR_API_KEY`
    - `KAVENEGAR_SENDER`
  - آیتم‌های operational در Consul discovery:
    - registration سرویس `notification-service`
    - health check با مسیر `/health`
    - `Service.ID` استاندارد: `nikplus-prd-online-shop-notification-service-5260`
    - `CheckID` مشتق‌شده: `service:nikplus-prd-online-shop-notification-service-5260`
- وضعیت شواهد:
  - audit محلی کد و کانفیگ: کامل
  - به‌روزرسانی wiring محلی bootstrap/fail-fast: کامل
  - verify خواندن keyهای Consul با token واقعی runtime: کامل در تاریخ 2026-04-13 UTC
  - verify خواندن secretهای Vault با token واقعی runtime: کامل در تاریخ 2026-04-13 UTC
  - verify registration و وضعیت `passing` در discovery: کامل در تاریخ 2026-04-13 UTC
  - smoke test واقعی روی runtime مستقر و وابسته به config/secret: کامل در تاریخ 2026-04-13 UTC
- شواهد runtime گرفته‌شده از سرور `198.51.100.155` در تاریخ 2026-04-13 UTC:
  - نسخه deploy شده NotificationService: `2.0.5`
  - `curl http://localhost:5260/health` از داخل کانتینر وضعیت healthy برگرداند
  - `curl http://localhost:5260/` از داخل کانتینر نسخه `2.0.5` را گزارش کرد
  - خواندن Consul KV با token واقعی runtime کلیدهای سرویس را از `nikplus/online-shop/prd/notification-service` برگرداند
  - مقادیر raw تأییدشده در Consul:
    - `notification-sms/templates/otp` = `93848`
    - `sms/default-provider` = `farapayamak`
  - خواندن Vault KV v2 با token واقعی runtime از `kv/data/nikplus/online-shop/prd/notification-service` کد `200` برگرداند
  - query مربوط به Consul discovery یعنی `v1/health/service/notification-service?passing=true` وضعیت `passing` برگرداند
  - cleanup عملیاتی انجام‌شده در تاریخ 2026-04-13 UTC:
    - `service/http-port` از prefix کانفیگ Consul سرویس حذف شد
    - `service/version` از prefix کانفیگ Consul سرویس حذف شد
    - tag نسخه در registration سرویس در Consul از `version:2.0.4` به `version:2.0.5` به‌روزرسانی شد
  - نرمال‌سازی naming مربوط به discovery در تاریخ 2026-04-13 UTC:
    - `Service.ID` قبلی: `notification-service-prd-1`
    - `Service.ID` فعلی: `nikplus-prd-online-shop-notification-service-5260`
    - `CheckID` فعلی: `service:nikplus-prd-online-shop-notification-service-5260`

## عیب‌یابی
- اگر startup در bootstrap پوش fail شد، وجود `VAPID_SUBJECT`، `VAPID_PUBLIC_KEY` و `VAPID_PRIVATE_KEY` را در لایه نهایی merged configuration بررسی کنید.
- اگر مقادیر متمرکز در `IConfiguration` ظاهر نشدند، `CONFIG_CENTER_PREFIX`، `SECRET_STORE_PATH`، tokenهای provider و ترتیب `AddConfigLoaderExtension()` را بررسی کنید.
- اگر verify بیرونی هنوز blocked است، migration را کامل اعلام نکنید؛ محدودیت دسترسی را صریح ثبت کنید و وضعیت checklist را شفاف نگه دارید.
- اگر در deploy بعدی نسخه runtime تغییر کرد، version گزارش‌شده در endpoint ریشه و tagهای registration در Consul را با هم دوباره verify کنید.

## تاریخچه تغییرات
- 2026-04-13: اولین نسخه چک‌لیست اختصاصی NotificationService با شواهد audit محلی، طبقه‌بندی keyهای runtime و ثبت وضعیت blocked برای verify بیرونی providerها اضافه شد.
- 2026-04-13: وضعیت blocked با شواهد واقعی سرور `198.51.100.155` جایگزین شد، keyهای عملیاتی از prefix کانفیگ Consul حذف شدند، و tag نسخه discovery با runtime deploy شده یعنی `2.0.5` هم‌تراز شد.
- 2026-04-13: نام‌گذاری discovery سرویس NotificationService با قرارداد canonical مربوط به `Service.ID` و `CheckID` هم‌راستا شد.

## مالکیت
- مالک: تیم NotificationService
- بازبین‌ها: Platform Engineering، DevOps

## خلاصه وضعیت
- وضعیت پیاده‌سازی migration: کامل
- وضعیت migration عملیاتی نهایی: برای runtime deploy شده `2.0.5` در تاریخ 2026-04-13 UTC کامل

## Purpose
این سند برای ثبت وضعیت migration زمان اجرای NotificationService و تفکیک موارد verify شده از موارد blocked استفاده می‌شود.

## Scope
این سند audit محلی، طبقه‌بندی runtime keyها، وضعیت bootstrap و verify عملیاتی را پوشش می‌دهد.

## Prerequisites
- دسترسی به سورس سرویس
- دسترسی به runtime واقعی برای verify نهایی

## Configuration
- پیشوند Consul: `nikplus/online-shop/prd/notification-service`
- مسیر Vault: `nikplus/online-shop/prd/notification-service`

## Run / Usage
- از این سند همراه با چک‌لیست سراسری migration استفاده کنید.

## Validation / Verification
- audit محلی کامل شده است.
- verify بیرونی providerها با دسترسی واقعی runtime انجام و ثبت شده است.

## Troubleshooting
- نبودن `VAPID_*` در merged configuration باید ابتدا بررسی شود.

## Change Log
- 2026-04-13: headingهای استاندارد و لینک‌های داکیومنت برای audit اضافه شد.
- 2026-04-13: شواهد واقعی Consul/Vault/discovery و cleanup عملیاتی سرور به سند اضافه شد.

## Ownership
- مالک: تیم NotificationService
