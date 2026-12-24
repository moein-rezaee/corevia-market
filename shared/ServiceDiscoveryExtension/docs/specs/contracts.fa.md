# قراردادهای ServiceDiscoveryExtension

[English](contracts.md) | فارسی

## API عمومی

- `IServiceDiscoveryService`
  - `ResolveOneAsync(serviceName)` => `ServiceEndpoint?`
  - `ResolveAllAsync(serviceName)` => `IReadOnlyCollection<ServiceEndpoint>`
- `IServiceDiscoveryProviderFactory`
  - `GetDefault()`
  - `Get(providerName)`
  - `GetAll()`

## قواعد رفتاری

- `serviceName` خالی باید fail-fast کرده و `InvalidOperationException` بدهد.
- Provider نامعتبر باید fail-fast کرده و `InvalidOperationException` بدهد.
- پاسخ HTTP ناموفق از Provider باید fail-fast کرده و `InvalidOperationException` بدهد.
- سرویس ناموجود در Provider باید نتیجه خالی برگرداند.

## قرارداد یکپارچه‌سازی در مصرف‌کننده‌ها

- مصرف‌کننده‌های سرویس باید resolve بیس‌یوآرال وابستگی‌ها را فقط با helper shared یعنی `ResolveBaseUrlOrThrow` انجام دهند.
- بازنویسی resolver دستی/ad hoc داخل کد سرویس‌ها (مثلاً متد محلی `ResolveServiceBaseUrl(...)`) غیرمنطبق است.
- مدیریت fallback کلیدهای legacy (`*_BASE_URL`) باید فقط در مسیر helper shared انجام شود.

## قواعد آداپتر Consul

- مسیر query: `v1/health/service/{service}?passing=true` وقتی `RequirePassing=true` باشد.
- اگر `ServiceDiscovery:Consul:Address` به صورت صریح provision نشده باشد، آداپتر باید از `CONSUL_HTTP_ADDR` به عنوان fallback استفاده کند.
- اگر `ServiceDiscovery:Consul:Token` به صورت صریح provision نشده باشد، آداپتر باید از `CONSUL_HTTP_TOKEN` به عنوان fallback استفاده کند.
- نگاشت endpoint:
  - `Address`: ابتدا `Service.Address` و در صورت خالی بودن `Node.Address`
  - `Port`: از `Service.Port`
  - `Status`: از اولین check status
  - `NodeName`: از `Node.Node`
- فیلتر نود:
  - وقتی `Consul.BlockedNodeNames` مقدار داشته باشد، endpointهای روی آن نودها باید حذف شوند، به شرطی که حداقل یک endpoint روی نود غیر بلاک‌شده موجود باشد.
  - اگر همه endpointها بلاک باشند و `Consul.RequireNonBlockedNode=true` باشد، provider باید `InvalidOperationException` بدهد.

## قرارداد نام‌گذاری

- نام سرویس باید از فرمت `nikplus-prd-online-shop-node-port` پیروی کند.
- مصرف‌کننده باید نام سرویس هدف را از config متمرکز بخواند و hardcode نکند.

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
