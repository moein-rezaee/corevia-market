[English](./contracts.md)

# مشخصات Contracts برای CacheService

## قرارداد عمومی
- متد extension مربوط به dependency injection و abstractionهای خروجی، سطح قرارداد عمومی این اکستنشن هستند.
- `ICacheService.TrySetAsync<T>(key, value, ttl, cancellationToken)` قرارداد atomic create-if-absent است.

## قرارداد رفتاری
- رفتار اکستنشن باید backward compatible بماند مگر اینکه به‌صورت صریح نسخه‌دهی شود.
- اعتبارسنجی provider/configuration باید سریع و با خطای شفاف انجام شود.
- `TrySetAsync` باید entry کش را فقط وقتی کلید از قبل وجود ندارد ایجاد کند.
- فراخوانی‌های هم‌زمان دریافت snapshot برای یک کلید اصلی کش (`GetOrFetchAsync` یا `RefreshAsync`) باید درون همان پردازه از یک دریافت در حال اجرا استفاده کنند.
- لغو انتظار یک مصرف‌کننده نباید دریافت مشترک مصرف‌کننده‌های دیگر را لغو کند؛ timeout سرویس یا کلاینت همچنان سقف زمانی عملیات است.
- semantics در Redis provider باید معادل `SET key value NX EX/PX ttl` باشد.
- Memory provider فقط parity درون‌پردازه‌ای برای local/test می‌دهد و تضمین runtime توزیع‌شده نیست.

## قرارداد سازگاری
- باید با سرویس‌های مصرف‌کننده‌ای که از API عمومی فعلی استفاده می‌کنند سازگار بماند.
- تغییرات breaking نیازمند version bump و به‌روزرسانی changelog/spec است.

## آخرین به‌روزرسانی
- 2026-06-18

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
