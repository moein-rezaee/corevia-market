# تغییرات مشخصات Gateway

[English](./changelog.md) | [فارسی](./changelog.fa.md)

## 0.4.6 (2026-09-06)
- برای مسیر محصولات، timeout صریح دو دقیقه‌ای در Ocelot اضافه شد تا خواندن کند کاتالوگ به محدودیت پیش‌فرض ۹۰ ثانیه‌ای گیت‌وی نخورد.
- نسخه انتشار Gateway در فایل پروژه API و کلید runtime `.env` به `1.0.26` افزایش یافت.

## 0.4.5 (2026-07-06)
- مسیر احراز هویت‌شده `PUT /v1/api/Me/Customer` از route مشتری در Ocelot عبور داده شد تا ویرایش پروفایل به CustomerService برسد و در gateway با ۴۰۴ fail نشود.
- نسخه انتشار Gateway در فایل پروژه API و کلید runtime `.env` به `1.0.23` افزایش یافت.

## 0.4.4 (2026-07-06)
- مسیر احراز هویت‌شده `/v1/api/Me/ProfileStatus` در Ocelot منتشر شد تا refresh وضعیت پروفایل دیگر از gateway خطای ۴۰۴ نگیرد.
- نسخه انتشار Gateway در فایل پروژه API و کلید runtime `.env` به `1.0.22` افزایش یافت.

## 0.4.3 (2026-04-14)
- منابع نسخه محلی سرویس با `1.0.17` همگام شد (`Gateway.Api.csproj` و `Gateway.Api/.env`).
- خوانایی واقعی providerها روی سرور برای `nikplus/online-shop/prd/gateway` تایید شد:
  - خواندن Consul KV با token runtime موفق بود.
  - خواندن Vault با وضعیت `200` انجام شد.
- رجیستری canonical گیت‌وی در Consul دوباره ثبت و وضعیت health آن `passing` تایید شد:
  - `ServiceID=nikplus-prd-online-shop-gateway-5280`
  - `CheckID=service:nikplus-prd-online-shop-gateway-5280`

## 0.4.2 (2026-04-12)
- سیم‌کشی startup برای `ServiceDiscoveryExtension` اضافه شد تا ثبت سرویس و چرخه health گیت‌وی از مسیر اکستنشن مشترک discovery مدیریت شود.
- ترتیب bootstrap متمرکز (`ConfigLoaderExtension` قبل از رجیستریشن‌های وابسته به کانفیگ) بدون تغییر حفظ شد.

## 0.4.1 (2026-04-10)
- startup گیت‌وی در برابر `SwaggerEndPoints` معیوب در کانفیگ متمرکز مقاوم شد و فرآیند دیگر crash نمی‌کند.
- تنزل graceful اضافه شد: در خطای `SwaggerForOcelot`، مسیرهای proxy فعال می‌مانند و خطا به‌صورت صریح لاگ می‌شود.
- شکاف spec بسته شد: اسکیمای اجباری آرایه‌ای برای `SwaggerEndPoints` در Consul تعریف شد و ساختار object نام‌دار به‌صورت صریح ممنوع شد.

## 0.4.0 (2026-04-09)
- مهاجرت bootstrap زمان اجرا در Gateway به Providerهای متمرکز (`ConfigLoaderExtension`، `ConfigCenterExtension`، `SecretStoreExtension`) انجام شد.
- تزریق CI برای شش کلید مشترک provider در deploy اضافه شد و suffix سرویس (`.../gateway`) در job مشتق‌سازی می‌شود.
- کانفیگ‌های غیرحساس JWT/Swagger/SwaggerEndPoints در Consul متمرکز شدند و `JWT_SECRET` به Vault منتقل شد.
- رفتار fallback قابل مشاهده (با warning log) از مسیر ConfigLoader برای اختلال موقت providerها اعمال شد.
- قرارداد رجیستری discovery در Consul برای `gateway` با health مسیر `/health` اضافه شد.

## 0.3.0 (2026-02-17)
- baseline عمومی با محتوای مبتنی بر منطق واقعی سرویس جایگزین شد.
- توضیحات صریح برای مسئولیت‌ها، وابستگی‌ها و سناریوهای منفی اضافه شد.

## 0.2.0 (2026-02-17)
- baseline اولیه فایل‌های `overview`، `contracts` و `acceptance` تکمیل شد.

## 0.1.0
- ایجاد baseline اولیه مشخصات سرویس.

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
