# تغییرات ServiceDiscoveryExtension

[English](changelog.md) | فارسی

## 1.0.3 (2026-04-30)

- پشتیبانی از فیلتر endpoint بر اساس نود با `Consul.BlockedNodeNames` اضافه شد.
- حالت سخت‌گیرانه `Consul.RequireNonBlockedNode` اضافه شد تا وقتی همه endpointهای کشف‌شده روی نودهای بلاک‌شده هستند، discovery fail-fast شود.
- نگاشت `NodeName` از `Node.Node` به مدل endpoint اضافه شد تا اعمال policy روی نود ممکن شود.

## 1.0.2 (2026-04-22)

- مسیر service discovery در صورت provision نشدن صریح `ServiceDiscovery:Consul:*` اکنون از کلیدهای bootstrap مشترک یعنی `CONSUL_HTTP_ADDR` و `CONSUL_HTTP_TOKEN` به عنوان fallback استفاده می‌کند.

## 1.0.1 (2026-04-15)

- قرارداد صریح مصرف‌کننده اضافه شد که resolve بیس‌یوآرال وابستگی‌ها باید با helper shared یعنی `ResolveBaseUrlOrThrow` انجام شود.
- استفاده از resolverهای دستی/ad hoc داخل سرویس‌ها به‌عنوان حالت غیرمنطبق مستند شد.

## 1.0.0

- اسکلت اکستنشن service discovery مبتنی بر provider اضافه شد.
- پیاده‌سازی provider مبتنی بر Consul برای resolve endpoint اضافه شد.
- ورودی DI برای ثبت سرویس‌ها اضافه شد.
- README و specs دو زبانه (overview/contracts/acceptance/changelog) اضافه شد.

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
