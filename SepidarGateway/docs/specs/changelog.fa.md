[English](./changelog.md) | [فارسی](./changelog.fa.md)

# تاریخچه تغییرات Spec در SepidarGateway

## 0.4.10 (2026-09-17)
- بدنه‌ی واقعی پاسخ سپیدار (`HttpRequestFailedException.Data["BodySnippet"]`) موقع شکست re-login خودکار در self-heal لاگ می‌شود، به‌جای فقط پیام عمومی «HTTP request failed with status code 400». این نیاز به‌صورت زنده پیش آمد: به‌محض این‌که ۰.۴.۹ باعث شد فراخوانی واقعی `RegisterAsync` انجام شود، سپیدار re-registration را برای serial دستگاه از قبل تأییدشده با `400` رد کرد، و بدون بدنه‌ی پاسخ اپراتور راهی برای فهمیدن دلیلش ندارد.
- metadata نسخه runtime سرویس به `1.0.44` افزایش یافت.

## 0.4.9 (2026-09-17)
- باگی در منطق self-heal نسخه ۰.۴.۸ رفع شد که باعث می‌شد اصلاً کاری انجام نده: قبل از re-login واقعی، `TryRefreshSessionAsync` دوباره session کش‌شده را می‌خواند و اگر هر مقدار غیرخالی برای `Authorization` داشت زودتر برمی‌گشت — اما session قدیمی و تازه ردشده هم همیشه یک `Authorization` غیرخالی دارد، پس فراخوانی واقعی `RegisterDeviceAndLoginAsync` هر بار skip می‌شد و handler دوباره با همان توکن منقضی retry می‌کرد. حالا فقط زمانی cache را «قبلاً توسط یک درخواست موازی refresh شده» در نظر می‌گیرد که `Authorization` کش‌شده با همان مقداری که تازه شکست خورده فرق کند.
- metadata نسخه runtime سرویس به `1.0.43` افزایش یافت.

## 0.4.8 (2026-09-17)
- `SepidarHeadersHandler` قابلیت self-heal گرفت: وقتی درخواست downstream به سپیدار واقعی با `401` برمی‌گردد، handler یک‌بار به‌صورت خودکار با همان serial دستگاه که قبلاً در session کش‌شده ذخیره شده (بدون نیاز به کد رجیستر جدید) دوباره `RegisterDeviceAndLoginAsync` را صدا می‌زند، session تازه را جایگزین می‌کند و همان درخواست را یک‌بار دیگر retry می‌کند.
- اگر re-login خودکار هم شکست بخورد (مثلاً چون خود سپیدار دیگر آن serial را قبول نمی‌کند و با خطایی مثل `412` عدم انطباق دستگاه رد می‌کند)، همان پاسخ خطای اصلی برگردانده می‌شود؛ این حالت فقط با یک کد رجیستر دستگاه جدید از اپراتور قابل حل است و self-heal نمی‌تواند آن را برطرف کند.
- یک `SemaphoreSlim` سراسری از race شدن چند re-login همزمان روی درخواست‌های موازی جلوگیری می‌کند.
- metadata نسخه runtime سرویس به `1.0.42` افزایش یافت.

## 0.4.6 (2026-09-06)
- برای تمام routeهایی که به REST سپیدار می‌رسند timeout دو دقیقه‌ای Ocelot اعمال شد تا خواندن کند کاتالوگ به قطع پیش‌فرض ۹۰ ثانیه‌ای نخورد.
- مقدار پیش‌فرض کلاینت HTTP به ۱۲۰ ثانیه رسید تا با قرارداد production یکسان باشد.
- metadata نسخه runtime سرویس به `1.0.40` افزایش یافت.

## 0.4.5 (2026-09-06)
- نسخه Generation سپیدار با تنظیمات production روی `112` هم‌راستا شد.
- metadata نسخه runtime سرویس SepidarGateway به `1.0.39` افزایش یافت.

## 0.4.4 (2026-08-05)
- بازسازی curl downstream از سطح Information به Debug منتقل شد و masking مربوط به Authorization حفظ شد.
- لاگ JSON محدود Docker با policy پنج فایل ۲۰ مگابایتی به Compose سرویس اضافه شد.
- metadata نسخه runtime سپیدارگیت‌وی به `1.0.37` افزایش یافت.

## 0.4.3 (2026-06-30)
- route نوشتن receipt مستقل با مسیر `POST /v1/api/Receipts/` اضافه شد تا InvoiceService بتواند رسید شارژ کیف پول و رسید خرید آنلاین قبل از ساخت invoice را ثبت کند.
- metadata نسخه runtime سرویس به `1.0.34` افزایش یافت.

## 0.4.2 (2026-04-14)
- منابع نسخه محلی سرویس با `1.0.30` همگام شد (`SepidarGateway.Api.csproj` و `SepidarGateway.Api/.env`).
- خوانایی واقعی providerها روی سرور برای `nikplus/online-shop/prd/sepidar-gateway` تایید شد:
  - خواندن Consul KV با token runtime موفق بود.
  - خواندن Vault با وضعیت `200` انجام شد.
- رجیستری canonical سپیدارگیت‌وی در Consul ثبت و وضعیت health آن `passing` تایید شد:
  - `ServiceID=nikplus-prd-online-shop-sepidar-gateway-5090`
  - `CheckID=service:nikplus-prd-online-shop-sepidar-gateway-5090`

## 0.4.1 (2026-04-12)
- سیم‌کشی startup برای `ServiceDiscoveryExtension` اضافه شد تا ثبت سرویس و چرخه health سپیدارگیت‌وی از مسیر اکستنشن مشترک discovery مدیریت شود.
- ترتیب bootstrap متمرکز (`ConfigLoaderExtension` قبل از رجیستریشن‌های وابسته به کانفیگ) بدون تغییر حفظ شد.

## 0.4.0 (2026-04-09)
- bootstrap سرویس SepidarGateway به providerهای متمرکز (`ConfigLoaderExtension`، `ConfigCenterExtension`، `SecretStoreExtension`) مهاجرت شد.
- تزریق شش کلید مشترک provider در job دیپلوی CI همراه با suffix سرویس (`.../sepidar-gateway`) اضافه شد.
- تنظیمات غیرحساس Sepidar/Jwt/Cache/HttpClientRest/Swagger به Consul منتقل شد.
- سکرت‌های `LOGIN_USERNAME`، `LOGIN_PASSWORD`، `JWT_SECRET` و `CACHE_ENCRYPTION_KEY` به Vault منتقل شد.
- قرارداد رجیستر discovery برای `sepidar-gateway` با مسیر سلامت `/gateway/v1/api/Health` اضافه شد.

## 0.3.0 (2026-02-17)
- baseline عمومی با محتوای spec وابسته به منطق سرویس جایگزین شد.
- مسئولیت‌ها، وابستگی‌ها و سناریوهای منفی به‌صورت صریح اضافه شدند.

## 0.2.0 (2026-02-17)
- baseline سطح سرویس برای `overview`، `contracts` و `acceptance` تکمیل شد.

## 0.1.0
- baseline اولیه spec سطح سرویس.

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
