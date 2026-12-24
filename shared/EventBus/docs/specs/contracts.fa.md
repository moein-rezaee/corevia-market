[English](./contracts.md)

# مشخصات Contracts برای EventBus

## قرارداد عمومی
- متد extension مربوط به dependency injection و abstractionهای خروجی، سطح قرارداد عمومی این اکستنشن هستند.

## قرارداد رفتاری
- رفتار اکستنشن باید backward compatible بماند مگر اینکه به‌صورت صریح نسخه‌دهی شود.
- اعتبارسنجی provider/configuration باید سریع و با خطای شفاف انجام شود.
- کلیدهای `EventBus:InboxEnabled`، `EventBus:OutboxEnabled` و `EventBus:ReplyEnabled` مستقل هستند و هرکدام قابل تنظیم‌اند.
- اگر Outbox فعال باشد ولی مخزن پایداری موجود نباشد، انتشار شکست می‌خورد تا موقعیت CDC جلو نرود.
- کلیدهای Redis با پیشوند `corevia:eventbus:` ساخته می‌شوند و طبق TTL منقضی می‌شوند.
- کلیدهای `EventBus:CircuitBreakerEnabled`، `EventBus:CircuitBreakerFailureThreshold` و `EventBus:CircuitBreakerOpenSeconds` circuit breaker ارسال broker را کنترل می‌کنند.
- کلیدهای `EventBus:RetryExponentialBackoff`، `EventBus:RetryMaxDelayMs` و `EventBus:RetryJitterMs` از retry هم‌زمان و رگباری جلوگیری می‌کنند.
- خطای handler نباید بلافاصله requeue شود؛ در صورت فعال بودن Redis Outbox، پیام با تأخیر از Redis دوباره تلاش می‌شود.

## قرارداد سازگاری
- باید با سرویس‌های مصرف‌کننده‌ای که از API عمومی فعلی استفاده می‌کنند سازگار بماند.
- تغییرات breaking نیازمند version bump و به‌روزرسانی changelog/spec است.

## آخرین به‌روزرسانی
- 2026-04-08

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
