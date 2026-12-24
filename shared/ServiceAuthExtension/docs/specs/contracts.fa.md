[English](./contracts.md)

# مشخصات Contracts برای ServiceAuthExtension

## قرارداد عمومی
- متد extension مربوط به dependency injection و abstractionهای خروجی، سطح قرارداد عمومی این اکستنشن هستند.

## قرارداد رفتاری
- رفتار اکستنشن باید backward compatible بماند مگر اینکه به‌صورت صریح نسخه‌دهی شود.
- اعتبارسنجی provider/configuration باید سریع و با خطای شفاف انجام شود.
- اعتبارسنجی allow-list مربوط به subject در EventAuth باید مقدار تنظیم‌شده را با claimهای `sub` یا `client_id` پاسخ introspection تطبیق دهد.
- `ServiceAuth:TokenEndpoint` یکی از این حالت‌ها را می‌پذیرد:
  - URL مطلق `http`/`https`،
  - مسیر نسبی مانند `/token` که باید نسبت به `ServiceAuth:IdentityBaseUrl` resolve شود.
- `ServiceAuth:IntrospectionEndpoint` یکی از این حالت‌ها را می‌پذیرد:
  - URL مطلق `http`/`https`،
  - مسیر نسبی مانند `/introspect` که باید نسبت به Identity discovery/base URL پیکربندی‌شده resolve شود.
- schemeهای مطلق غیر HTTP مثل `file://` نامعتبر هستند و باید خطای صریح بدهند.

## قرارداد پیکربندی مصرف‌کننده Discovery
- resolve شدن endpoint مربوط به Identity باید از `ServiceDiscovery:Services:Identity` با کلیدهای `ServiceName` و/یا `ServiceNames` و `Scheme` پشتیبانی کند.
- `ServiceAuth:IdentityBaseUrl` مسیر fallback اختیاری است و در صورت وجود پیکربندی discovery نباید اجباری باشد.
- fallback سازگار با کلید legacy یعنی `IDENTITY_BASE_URL` (که داخل `IConfiguration` لود شده) باید حفظ شود.
- در سرویس‌هایی که پیکربندی discovery برای Identity را فعال می‌کنند، کلیدهای مستقیم base-url مربوط به Identity باید از Vault حذف شوند مگر اینکه fallback صریح در spec تعریف شده باشد.

## قرارداد سازگاری
- باید با سرویس‌های مصرف‌کننده‌ای که از API عمومی فعلی استفاده می‌کنند سازگار بماند.
- تغییرات breaking نیازمند version bump و به‌روزرسانی changelog/spec است.

## آخرین به‌روزرسانی
- 2026-07-03
