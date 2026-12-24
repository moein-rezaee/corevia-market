# ServiceDiscoveryExtension

[English](README.md) | فارسی

اکستنشن اشتراکی برای Service Discovery با معماری Provider-based.

## قابلیت‌ها

- اینترفیس عمومی برای کشف سرویس
- انتخاب Provider پیش‌فرض از طریق پیکربندی
- Provider مبتنی بر Consul برای یافتن endpoint در زمان اجرا
- Fail-fast برای provider نامعتبر یا خطای فراخوانی provider

## نصب

Project reference را اضافه کنید:

```xml
<ProjectReference Include="..\ServiceDiscoveryExtension\ServiceDiscoveryExtension.csproj" />
```

## پیکربندی

```json
{
  "ServiceDiscovery": {
    "DefaultProvider": "Consul",
    "Consul": {
      "Enabled": true,
      "Address": "http://127.0.0.1:8500",
      "Token": "",
      "RequirePassing": true,
      "TimeoutSeconds": 5,
      "BlockedNodeNames": ["server"],
      "RequireNonBlockedNode": true
    }
  }
}
```

اگر `ServiceDiscovery:Consul:Address` یا `ServiceDiscovery:Consul:Token` به صورت صریح provision نشده باشد، اکستنشن از کلیدهای bootstrap مشترک `CONSUL_HTTP_ADDR` و `CONSUL_HTTP_TOKEN` استفاده می‌کند.

قرارداد نام سرویس (استاندارد پروژه):
- `nikplus-prd-online-shop-node-port`
- مثال: `nikplus-prd-online-shop-sepidar-gateway-5090`

## استفاده

```csharp
builder.Services.AddServiceDiscoveryExtension(builder.Configuration);
```

نمونه resolve:

```csharp
public sealed class MyClient(IServiceDiscoveryService discovery, IConfiguration configuration)
{
    public string GetBaseUrl()
    {
        return discovery.ResolveBaseUrlOrThrow(configuration, "Catalog");
    }
}
```

قاعده مهم یکپارچه‌سازی:
- در سرویس‌ها resolver دستی/ad hoc ننویسید.
- برای یکسان ماندن رفتار discovery-first + fallback فقط از `ResolveBaseUrlOrThrow` استفاده کنید.

## قراردادها

- Provider ناموجود: پرتاب `InvalidOperationException`
- خطای HTTP در Provider: پرتاب `InvalidOperationException`
- سرویس ناموجود: خروجی خالی/`null`

## Specs

- [Overview](docs/specs/overview.fa.md)
- [Contracts](docs/specs/contracts.fa.md)
- [Acceptance](docs/specs/acceptance.fa.md)
- [Changelog](docs/specs/changelog.fa.md)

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
- 2026-04-30: فیلتر endpoint بر اساس نود با `BlockedNodeNames` و حالت سخت‌گیرانه `RequireNonBlockedNode` برای افزایش reliability در برابر نودهای رزرو/سرور اضافه شد.
- 2026-04-22: fallback به `CONSUL_HTTP_ADDR` و `CONSUL_HTTP_TOKEN` اضافه شد تا در نبود کلیدهای صریح `ServiceDiscovery:Consul:*` مسیر discovery از کار نیفتد.
- 2026-04-15: قاعده صریح مصرف‌کننده اضافه شد: استفاده از `ResolveBaseUrlOrThrow` اجباری است و resolver دستی مجاز نیست.
## Ownership

مسئول و نگهداری.
