[English](./acceptance.md)

# مشخصات Acceptance برای ServiceAuthExtension

## سناریو 1: ثبت سرویس
- Given پیکربندی معتبر وجود داشته باشد
- When متد ثبت اکستنشن اجرا شود
- Then سرویس‌های موردنیاز از DI قابل resolve باشند

## سناریو 2: رفتار زمان اجرا
- Given اکستنشن پیکربندی شده باشد
- When مصرف‌کننده از قرارداد اکستنشن استفاده کند
- Then رفتار مطابق مسئولیت‌های مستندشده اکستنشن باشد
- And اعتبارسنجی allow-list مربوط به EventAuth وقتی مقدار پیکربندی‌شده با `sub` یا `client_id` پاسخ introspection برابر باشد موفق شود
- And مقدار `ServiceAuth:TokenEndpoint=/token` نسبت به `ServiceAuth:IdentityBaseUrl` resolve شود و به‌عنوان URL محلی فایل تفسیر نشود
- And مقدار `ServiceAuth:IntrospectionEndpoint=/introspect` نسبت به Identity discovery/base URL resolve شود و به‌عنوان URL محلی فایل تفسیر نشود

## سناریو 3: رفتار خطا
- Given پیکربندی بحرانی ناقص یا نامعتبر باشد
- When اکستنشن initialize شود
- Then خطا به‌صورت صریح و قابل اقدام برگردد

## آخرین به‌روزرسانی
- 2026-07-03
