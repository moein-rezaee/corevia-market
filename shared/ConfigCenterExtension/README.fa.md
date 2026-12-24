[English](./README.md)

# ConfigCenterExtension (فارسی)

Metadata:
- Last Updated: 2026-04-07
- Owner: Platform Engineering
- Status: Active
- Version: 1.0.0

## Purpose
ارائه یک اکستنشن با معماری پورت-اداڤتر برای مدیریت کانفیگ‌های غیرحساس runtime.
پروایدر فعلی Consul KV است و در آینده پروایدرهای جدید بدون تغییر قرارداد مصرف سرویس قابل اضافه شدن هستند.

## Scope
- خواندن مقدار کانفیگ بر اساس key.
- خواندن مجموعه کانفیگ بر اساس prefix.
- factory برای انتخاب پروایدر پیش‌فرض یا پروایدر مشخص.

## Prerequisites
- Consul از runtime قابل دسترس باشد.
- در صورت فعال بودن ACL، توکن معتبر تزریق شود.
- سرویس به DI و IConfiguration/IHttpClientFactory دسترسی داشته باشد.

## Configuration
- `ConfigCenter:DefaultProvider` (پیش‌فرض: `Consul`)
- `ConfigCenter:Consul:Address` یا `CONSUL_HTTP_ADDR`
- `ConfigCenter:Consul:Token` یا `CONSUL_HTTP_TOKEN`
- `ConfigCenter:Consul:KeyPrefix`
- `ConfigCenter:Consul:TimeoutSeconds`

نمونه:

```json
{
  "ConfigCenter": {
    "DefaultProvider": "Consul",
    "Consul": {
      "Address": "http://consul:8500",
      "KeyPrefix": "nikplus/online-shop/prd/notification-service",
      "TimeoutSeconds": 10
    }
  }
}
```

## Run / Usage
ثبت در `Program.cs`:

```csharp
builder.Services.AddConfigCenterExtension(builder.Configuration);
// یا fail-fast
builder.Services.AddConfigCenterExtensionWithValidation(builder.Configuration);
```

نمونه مصرف در سرویس:

```csharp
public class SmsSettingsReader
{
    private readonly IConfigCenterService _configCenter;

    public SmsSettingsReader(IConfigCenterService configCenter)
    {
        _configCenter = configCenter;
    }

    public async Task<string?> GetDefaultProviderAsync(CancellationToken ct)
    {
        return await _configCenter.GetValueAsync("sms/default-provider", ct);
    }
}
```

## Validation / Verification
- پروژه extension build شود.
- در حالت validation نبود آدرس Consul باید خطای واضح بدهد.
- خواندن KV به‌صورت raw و recurse تست شود.

## Troubleshooting
- `401/403`: توکن ACL وجود ندارد یا دسترسی کافی ندارد.
- `404`: key/prefix در Consul KV وجود ندارد.
- Timeout: آدرس Consul، شبکه و timeout را بررسی کنید.

## Change Log
- 2026-04-07: نسخه اولیه اکستنشن با پروایدر Consul و قراردادهای factory/service.

## Ownership
- Owner: Platform Engineering
