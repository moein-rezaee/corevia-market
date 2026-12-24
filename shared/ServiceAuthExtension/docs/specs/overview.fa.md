[English](./overview.md)

# مشخصات Overview برای ServiceAuthExtension

## هدف
تعریف محدوده و مسئولیت‌های اکستنشن shared با نام ServiceAuthExtension.

## محدوده
- رفتار زمان اجرا که این اکستنشن ارائه می‌کند.
- مرزهای dependency injection و یکپارچه‌سازی.
- پیکربندی مورد انتظار و الزامات سازگاری.
- رفتار resolve کردن endpoint مربوط به token برای دریافت توکن service-to-service.
- رفتار resolve کردن endpoint مربوط به EventAuth introspection برای اعتبارسنجی توکن‌های EventBus مصرف‌شده.

## خارج از محدوده
- منطق کسب‌وکاری اختصاصی سرویس‌ها.
- مالکیت قرارداد API بین سرویس‌ها.

## آخرین به‌روزرسانی
- 2026-07-03
