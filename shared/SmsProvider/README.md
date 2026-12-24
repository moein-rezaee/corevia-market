[فارسی](./README.fa.md)

# SmsProvider


Shared extension for **sending SMS messages** via multiple providers (Farapayamak, Kavenegar).

## Purpose

This extension provides:
- Unified SMS sending interface
- Multiple provider support with runtime selection
- Factory pattern for provider access
- Configuration-driven provider selection

## Supported Providers

| Provider | Status | Required Config |
|----------|--------|-----------------|
| Farapayamak | ✅ Active | `FARAPAYAMAK_USERNAME`, `FARAPAYAMAK_PASSWORD`, `FARAPAYAMAK_FROM` (for non-template send) |
| Kavenegar | ✅ Available | `KAVENEGAR_API_KEY`, `KAVENEGAR_SENDER` |

## Usage

### 1. Add package reference

```xml
<ItemGroup>
  <ProjectReference Include=".../shared/SmsProvider/SmsProvider.csproj" />
</ItemGroup>
```

### 2. Configure in appsettings.json

```json
{
  "Sms": {
    "DefaultProvider": "Farapayamak"
  }
}
```

### 3. Configure secrets in .env

```bash
# Farapayamak
FARAPAYAMAK_USERNAME=your-username
FARAPAYAMAK_PASSWORD=your-password
FARAPAYAMAK_FROM=your-sender-number

# Or Kavenegar
KAVENEGAR_API_KEY=your-api-key
KAVENEGAR_SENDER=your-sender
```

### 4. Register in Program.cs

```csharp
using SmsExtension;

builder.Services.AddSmsExtension(builder.Configuration);
```

### 5. Use ISmsProvider

```csharp
using SmsExtension.Abstractions;

public class NotificationService
{
    private readonly ISmsProvider _smsProvider;

    public NotificationService(ISmsProvider smsProvider)
    {
        _smsProvider = smsProvider;
    }

    public async Task SendOtpAsync(string phone, string code)
    {
        var result = await _smsProvider.SendAsync(new SmsMessage
        {
            Mobile = phone,
        });
    }
}
```

### Using Factory for Specific Provider

```csharp
using SmsExtension.Abstractions;

public class NotificationService
{
    private readonly ISmsProviderFactory _factory;

    public NotificationService(ISmsProviderFactory factory)
    {
        _factory = factory;
    }

    public async Task SendViaKavenegarAsync(string phone, string message)
    {
        var provider = _factory.Get(SmsProviderKind.Kavenegar);
        await provider.SendAsync(new SmsMessage
        {
            Mobile = phone,
            Text = message
        });
    }
}
```

### Farapayamak Template / Shared Service Number

```csharp
var result = await _smsProvider.SendAsync(new SmsMessage
{
    Mobile = "09xxxxxxxxx",
    TemplateId = "12345", // bodyId
    TemplateParameters = new[] { "654321", "OnlineShop" }
});
```

### Farapayamak Scheduled Template Send

```csharp
var result = await _smsProvider.SendAsync(new SmsMessage
{
    Mobile = "09xxxxxxxxx",
    TemplateId = "12345", // bodyId
    TemplateParameters = new[] { "654321", "OnlineShop" },
    ScheduleAt = DateTimeOffset.Parse("2026-02-14T15:20:00+03:30")
});
```

## Configuration Reference

| Setting | Env Variable | Description |
|---------|--------------|-------------|
| `Sms:DefaultProvider` | - | Default provider name |
| - | `FARAPAYAMAK_USERNAME` | Farapayamak username |
| - | `FARAPAYAMAK_PASSWORD` | Farapayamak password |
| - | `FARAPAYAMAK_FROM` | Farapayamak sender number (required for non-template send) |
| - | `KAVENEGAR_API_KEY` | Kavenegar API key |
| - | `KAVENEGAR_SENDER` | Kavenegar sender |

## Error Handling

SMS failures throw exceptions with details:
- Network errors
- Invalid credentials
- Rate limiting
- Invalid phone number

---


|---------|-------|---------------|


```csharp
using SmsExtension;
using SmsExtension.Abstractions;

builder.Services.AddSmsExtension(builder.Configuration);

await _smsProvider.SendAsync(new SmsMessage
{
    Mobile = phone,
    Text = message
});
```


```csharp
await _smsProvider.SendAsync(new SmsMessage
{
    Mobile = "09xxxxxxxxx",
    TemplateId = "12345",
    TemplateParameters = new[] { "654321", "OnlineShop" }
});
```


```csharp
await _smsProvider.SendAsync(new SmsMessage
{
    Mobile = "09xxxxxxxxx",
    TemplateId = "12345",
    TemplateParameters = new[] { "654321", "OnlineShop" },
    ScheduleAt = DateTimeOffset.Parse("2026-02-14T15:20:00+03:30")
});
```


## Purpose
This document exists to provide actionable, up-to-date guidance for this component.

## Scope
This document covers operational usage, maintenance expectations, and integration boundaries.

## Prerequisites
- Required runtime dependencies are installed.
- Required environment values are configured.
- Required access permissions are available.

## Configuration
- Keep runtime-sensitive values in real/main environment files.
- Keep version values synchronized between project version source and main environment.

## Run / Usage
- Follow the commands and workflows already documented in this file.
- Use repository scripts where available.

## Validation / Verification
- Validate behavior with existing test/health-check commands.
- Validate docs quality with: `scripts/docs/audit.sh`.

## Troubleshooting
- Check service logs and recent config/version changes.
- Re-verify main environment values before rollback decisions.

## Change Log
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
