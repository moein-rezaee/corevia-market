[English](./README.md)

# SecretStoreExtension (فارسی)

Metadata:
- Last Updated: 2026-04-07
- Owner: Platform Engineering
- Status: Active
- Version: 1.0.0

## Purpose
ارائه یک اکستنشن با معماری پورت-اداڤتر برای مدیریت سکرت‌ها در سرویس‌ها.
پروایدر فعلی Vault است و در آینده می‌توان پروایدرهای جدید را بدون تغییر قرارداد مصرف سرویس اضافه کرد.

## Scope
- abstraction برای خواندن/نوشتن سکرت در سرویس‌ها.
- factory برای انتخاب پروایدر پیش‌فرض یا پروایدر مشخص.
- پیاده‌سازی اداپتر Vault.

## Prerequisites
- Vault از runtime قابل دسترس باشد.
- توکن runtime از مسیر امن (env) تزریق شود.
- سرویس به DI و IConfiguration/IHttpClientFactory دسترسی داشته باشد.

## Configuration
- `SecretStore:DefaultProvider` (پیش‌فرض: `Vault`)
- `VAULT_MOUNT` (کلید bootstrap ترجیحی برای mount مربوط به Vault KV v2)
- `SecretStore:Vault:Address` یا `VAULT_ADDR`
- `SecretStore:MountPath` / `SecretStore:Vault:Mount` (fallback محلی سازگار با گذشته، پیش‌فرض: `kv`)
- `SecretStore:Vault:TokenEnvVar` (پیش‌فرض: `VAULT_TOKEN`)
- `SecretStore:Vault:TimeoutSeconds`

نمونه:

```json
{
  "SecretStore": {
    "DefaultProvider": "Vault",
    "Vault": {
      "Address": "http://vault:8200",
      "TokenEnvVar": "VAULT_TOKEN",
      "TimeoutSeconds": 10
    }
  }
}
```

## Run / Usage
ثبت در `Program.cs`:

```csharp
builder.Services.AddSecretStoreExtension(builder.Configuration);
// یا fail-fast
builder.Services.AddSecretStoreExtensionWithValidation(builder.Configuration);
```

نمونه مصرف در سرویس:

```csharp
public class TokenIssuer
{
    private readonly ISecretStoreService _secretStore;

    public TokenIssuer(ISecretStoreService secretStore)
    {
        _secretStore = secretStore;
    }

    public async Task<string?> GetJwtSecretAsync(CancellationToken ct)
    {
        return await _secretStore.GetSecretAsync(
            "prd/notification-service",
            "JWT_SECRET",
            ct);
    }
}
```

## Validation / Verification
- پروژه extension build شود.
- در حالت validation نبود آدرس Vault باید خطای واضح بدهد.
- در تست یکپارچه، خواندن/نوشتن KV v2 بررسی شود.

## Troubleshooting
- `401/403`: توکن runtime وجود ندارد یا policy کافی نیست.
- `404`: مسیر سکرت در mount وجود ندارد.
- Timeout: آدرس Vault، شبکه و timeout را بررسی کنید.

## Change Log
- 2026-04-07: نسخه اولیه اکستنشن با پروایدر Vault و قراردادهای factory/service.

## Ownership
- Owner: Platform Engineering
