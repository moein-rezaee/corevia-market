# پذیرش ServiceDiscoveryExtension

[English](acceptance.md) | فارسی

## عملکردی

- با ثبت `AddServiceDiscoveryExtension(configuration)` این سرویس‌ها ثبت می‌شوند:
  - `IServiceDiscoveryProviderFactory`
  - `IServiceDiscoveryService`
  - Provider مربوط به Consul
- Resolve سرویس سالم موجود باید endpoint برگرداند.
- Resolve سرویس ناموجود باید null/خالی برگرداند.

## مدیریت خطا

- نام سرویس خالی باید `InvalidOperationException` بدهد.
- نام provider نامعتبر باید `InvalidOperationException` بدهد.
- پاسخ HTTP ناموفق از Consul باید `InvalidOperationException` بدهد.

## پیکربندی

- provider پیش‌فرض در نبود مقدار، `Consul` است.
- اگر `Consul.TimeoutSeconds <= 0` باشد در setup کلاینت به `5` نرمال می‌شود.
- اگر `ServiceDiscovery:Consul:Address` provision نشده باشد، اکستنشن باید آدرس Consul را از `CONSUL_HTTP_ADDR` بردارد.
- اگر `ServiceDiscovery:Consul:Token` provision نشده باشد، اکستنشن باید توکن Consul را از `CONSUL_HTTP_TOKEN` بردارد.
- اگر `Consul.BlockedNodeNames` شامل نودی مثل `server` باشد و endpoint غیر بلاک‌شده موجود باشد، endpointهای نود بلاک‌شده در خروجی resolve حذف می‌شوند.
- اگر همه endpointها بلاک باشند و `Consul.RequireNonBlockedNode=true` باشد، discovery باید `InvalidOperationException` بدهد.

## مستندات

- README دو زبانه وجود دارد و به specs لینک می‌دهد.
- specs دو زبانه وجود دارد و لینک متقابل دارند.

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
