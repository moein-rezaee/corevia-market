[English](./overview.md)

# مشخصات Overview برای CDCExtension

## هدف
تعریف محدوده و مسئولیت‌های اکستنشن shared با نام CDCExtension.

## محدوده
- رفتار زمان اجرا که این اکستنشن ارائه می‌کند.
- مرزهای dependency injection و یکپارچه‌سازی.
- پیکربندی مورد انتظار و الزامات سازگاری.
- bootstrap مربوط به SQL Server CDC برای دیتابیس و جدول‌های source که mapping شده‌اند.
- فعال‌سازی capture در SQL Server CDC، شامل تلاش مستقیم برای start کردن capture job قبل از fallback به service-control مربوط به SQL Server Agent.
- پشتیبانی از SQL Server Change Tracking برای editionهایی مانند Express با تشخیص فعال‌بودن دیتابیس از طریق `sys.change_tracking_databases`.

## خارج از محدوده
- منطق کسب‌وکاری اختصاصی سرویس‌ها.
- مالکیت قرارداد API بین سرویس‌ها.

## آخرین به‌روزرسانی
- 2026-08-25
