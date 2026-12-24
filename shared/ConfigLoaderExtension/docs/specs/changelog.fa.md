[English](./changelog.md)

# تاریخچه تغییرات ConfigLoaderExtension

## 1.1.6 - 2026-08-05
- cache اتمیک service-scoped برای Consul/Vault اضافه شد تا snapshot seed شده توسط installer در restart یا قطعی مصرف شود.
- fallback startup به آخرین snapshot کامل و refresh hosted پنج‌دقیقه‌ای اضافه شد؛ جایگزینی cache فقط پس از موفقیت هر دو provider انجام می‌شود.

## 1.1.5 - 2026-06-18
- اعمال مجدد environment variables بعد از merge متمرکز حذف شد.
- مقدارهای موفق Consul/Vault اکنون fallbackهای compatibility محلی را override می‌کنند و مقدار local فقط هنگام failure یا نبود کلید متمرکز باقی می‌ماند.

## 1.1.4 - 2026-06-16
- `RuntimeEnvironmentFileLoader` اکنون فایل‌های `.env` در working directory و کنار executable را هر دو load می‌کند، بدون اینکه مقادیر موجود process/current را override کند.
- مقدارهای placeholder خالی در `.env` نادیده گرفته می‌شوند تا در پکیج نصب‌شده، secretهای متمرکز Vault را در merge نهایی environment override نکنند.
- rule ریشه `Directory.Build.targets` اضافه شد تا فایل‌های `.env` سرویس‌ها در خروجی publish پکیج native کپی شوند.

## 1.1.3 - 2026-06-16
- هندلینگ service-scoped مسیرهای bootstrap برای نصب پکیج native بازگردانده شد.
- `CONFIG_CENTER_PREFIX` و `SECRET_STORE_PATH` مقدارهای bootstrap اجباری هستند و دیگر به مسیر سخت‌کدشده یک سرویس fallback نمی‌شوند.
- ConfigCenter با prefix اختصاصی سرویس query می‌شود و کلیدهای absolute برگشتی قبل از نگاشت به کلیدهای .NET نرمال می‌شوند.

## 1.1.2 - 2026-06-13
- `RuntimeEnvironmentFileLoader` اضافه شد تا وقتی working directory فعلی فایل `.env` ندارد، فایل `.env` از مسیر executable منتشرشده load شود.
- سرویس‌های API به loader مشترک runtime env قبل از ساخت `WebApplicationBuilder` متصل شدند.
- target ریشه publish اضافه شد تا فایل‌های `.env` سرویس‌های API در خروجی publish پکیج native کپی شوند.

## 1.1.1 - 2026-04-09
- لاگ هشدار صریح برای فعال شدن fallback در `ConfigLoaderService` (در زمان اختلال Consul/Vault) اضافه شد.
- الزام مشاهده‌پذیری fallback در contracts/acceptance به‌روزرسانی شد.

## 1.1.0 - 2026-04-08
- لایه abstraction با `IConfigurationBootstrapService` و `IConfigurationKeyMapper` اضافه شد.
- منطق orchestration از `DependencyInjection` به `Core/ConfigLoaderService` منتقل شد.

## 1.0.0 - 2026-04-08
- انتشار اولیه.
- افزودن اکستنشن shared برای bootstrap زمان اجرا و ادغام config/secret متمرکز.
- افزودن mapper تبدیل کلیدهای kebab-case به کلیدهای section در .NET.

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
