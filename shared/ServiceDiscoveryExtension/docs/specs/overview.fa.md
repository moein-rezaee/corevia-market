# نمای کلی ServiceDiscoveryExtension

[English](overview.md) | فارسی

## هدف

ارائه abstraction مشترک برای Service Discovery تا سرویس‌ها بدون hardcode کردن آدرس‌های داخلی، endpoint را در زمان اجرا resolve کنند.

## دامنه

- در دامنه:
  - abstraction ارائه‌دهنده‌ها
  - پیاده‌سازی مبتنی بر Consul
  - ثبت DI و bind پیکربندی
- خارج از دامنه:
  - مدیریت lifecycle ثبت سرویس
  - retry/circuit-breaker برای فراخوانی سرویس‌های پایین‌دستی

## معماری

- `Abstractions`: قراردادهای provider/factory/service
- `Core`: options، مدل endpoint، factory و service facade
- `Consul`: پیاده‌سازی provider با Consul health API

## قرارداد پیکربندی

ریشه پیکربندی: `ServiceDiscovery`

- `DefaultProvider` (string، پیش‌فرض: `Consul`)
- `Consul.Enabled` (bool)
- `Consul.Address` (string)
- `Consul.Token` (string، اختیاری)
- `Consul.RequirePassing` (bool)
- `Consul.TimeoutSeconds` (int)
- `Consul.BlockedNodeNames` (آرایه رشته‌ای، اختیاری)
- `Consul.RequireNonBlockedNode` (bool، پیش‌فرض: `false`)

اگر `ServiceDiscovery:Consul:Address` تنظیم نشده باشد، اکستنشن از کلید bootstrap مشترک `CONSUL_HTTP_ADDR` استفاده می‌کند.
اگر `ServiceDiscovery:Consul:Token` تنظیم نشده باشد، اکستنشن از کلید bootstrap مشترک `CONSUL_HTTP_TOKEN` استفاده می‌کند.

وقتی `Consul.BlockedNodeNames` شامل نام نود باشد (مثلا `server`)، endpointهای resolve شده از آن نودها از خروجی حذف می‌شوند.
اگر همه endpointهای resolve شده روی نودهای بلاک‌شده باشند و `Consul.RequireNonBlockedNode=true` باشد، discovery باید fail-fast شود.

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
