[English](./changelog.md)

# تاریخچه تغییرات ServiceAuthExtension

## 1.0.3 - 2026-07-03
- رفع resolve شدن endpoint مربوط به EventAuth introspection تا `/introspect` در macOS به‌عنوان مسیر نسبی Identity استفاده شود و به URL نوع `file://` تبدیل نشود.
- محدود کردن URLهای مطلق introspection به schemeهای `http` و `https`.

## 1.0.0 - 2026-04-08
- baseline سطح spec و حاکمیت مستندسازی برای اکستنشن ایجاد شد.
