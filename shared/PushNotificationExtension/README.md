[فارسی](./README.fa.md)

# PushNotificationExtension


Push Notification Extension with Web Push support. Self-hosted, no external dependencies like Firebase.

## Features

- **VAPID Authentication**: RFC 8292 compliant
- **Encryption**: RFC 8291 (aes128gcm)
- **Multi-Provider**: Factory pattern for multiple providers
- **Multi-Tenant**: Tenant-aware API
- **Pure .NET**: No external libraries needed

## Architecture (Ports and Adapters)

```
PushNotificationExtension/
├── Abstractions/              # Ports (Interfaces)
│   ├── IPushNotificationService.cs
│   ├── IPushNotificationServiceFactory.cs
│   ├── PushSubscription.cs
│   ├── PushNotificationPayload.cs
│   └── PushSendResult.cs
├── Core/                      # Domain
│   ├── PushNotificationOptions.cs
│   ├── PushProviderKind.cs
│   └── PushNotificationServiceFactory.cs
├── WebPush/                   # Adapter (Web Push Provider)
│   ├── WebPushOptions.cs
│   ├── WebPushService.cs
│   ├── VapidHelper.cs
│   └── WebPushEncryption.cs
└── DependencyInjection.cs
```

## Configuration

### Environment Variables (Required)

```env
# VAPID Subject - identifies who is sending notifications
# Format: mailto:email@domain.com or https://domain.com
VAPID_SUBJECT=mailto:info@nikplusco.ir

# VAPID Public Key - shared with clients for subscription
# Base64 URL encoded, ~87 characters
VAPID_PUBLIC_KEY=BPK...

# VAPID Private Key - keep secret, never expose
# Base64 URL encoded, ~43 characters
VAPID_PRIVATE_KEY=abc...
```

### appsettings.json (Optional)

```json
{
  "PushNotification": {
    "DefaultProvider": "WebPush",
    "DefaultIcon": "/icons/icon-192x192.svg",
    "DefaultBadge": "/icons/icon-72x72.svg",
    "DefaultTtl": 86400
  }
}
```

## Usage

### 1. Register in Program.cs

```csharp
// Basic registration (won't fail if not configured)
builder.Services.AddPushNotificationExtension(builder.Configuration);

// Or with fail-fast validation
builder.Services.AddPushNotificationExtensionWithValidation(builder.Configuration);
```

### 2. Get Public Key (for client subscription)

```csharp
// Using factory
var factory = serviceProvider.GetRequiredService<IPushNotificationServiceFactory>();
var pushService = factory.GetDefault();
var publicKey = pushService.GetPublicKey();

// Or inject directly
[ApiController]
public class PushController : ControllerBase
{
    private readonly IPushNotificationService _pushService;
    
    public PushController(IPushNotificationServiceFactory factory)
    {
        _pushService = factory.GetDefault();
    }
    
    [HttpGet("vapid-key")]
    public IActionResult GetVapidKey() => Ok(new { publicKey = _pushService.GetPublicKey() });
}
```

### 3. Send Push Notification

```csharp
var payload = new PushNotificationPayload
{
    Url = "/orders/1234",
    Category = "orders"
};

// Single subscription
var success = await pushService.SendAsync(subscription, payload);

// Batch
var result = await pushService.SendBatchAsync(subscriptions, payload);
Console.WriteLine($"Sent: {result.SentCount}, Failed: {result.FailedCount}");
```

## Generate VAPID Keys

### Option 1: Using included helper

```csharp
var (publicKey, privateKey) = VapidHelper.GenerateVapidKeys();
Console.WriteLine($"Public Key: {publicKey}");
Console.WriteLine($"Private Key: {privateKey}");
```

### Option 2: Using Node.js

```bash
npx web-push generate-vapid-keys
```

### Option 3: Using OpenSSL

```bash
# Generate private key
openssl ecparam -genkey -name prime256v1 -out vapid_private.pem

# Extract public key
openssl ec -in vapid_private.pem -pubout -out vapid_public.pem

# Convert to base64url (requires additional processing)
```

## Multi-Tenant Support

The extension supports multi-tenant scenarios through the `tenantId` parameter:

```csharp
// Get service for specific tenant
var pushService = factory.GetDefault(tenantId: "tenant-123");

// Send with tenant context
await pushService.SendAsync(subscription, payload, tenantId: "tenant-123");
```

For full multi-tenant VAPID key support, implement tenant-specific `WebPushOptions` configuration.

## Adding New Providers

1. Create new folder under provider name (e.g., `Firebase/`)
2. Implement `IPushNotificationService`
3. Add provider constant to `PushProviderKind`
4. Register in `DependencyInjection.cs`

Example structure for Firebase:
```
├── Firebase/
│   ├── FirebaseOptions.cs
│   └── FirebasePushService.cs
```

## Security Notes

- **VAPID_PRIVATE_KEY**: Never commit to source control, never log, never expose to clients
- **VAPID_PUBLIC_KEY**: Safe to share with clients
- **VAPID_SUBJECT**: Identifies your server; use `mailto:` or `https://` URL
- All encryption is end-to-end using AES-128-GCM

## Browser Support

| Browser | Desktop | Mobile |
|---------|---------|--------|
| Chrome | ✅ | ✅ |
| Firefox | ✅ | ✅ |
| Edge | ✅ | ✅ |
| Safari | ✅ (16.4+) | ✅ (iOS 16.4+) |

## What is VAPID Subject?

The VAPID Subject (`VAPID_SUBJECT`) identifies who is sending the push notifications. It's required by RFC 8292 and serves as:

1. **Contact Information**: Push services (like Google's FCM, Mozilla's autopush) can contact you if there are issues
2. **Identity Verification**: Helps push services verify the sender
3. **Debugging**: Useful for tracing notification issues

**Format options:**
- `mailto:support@yourdomain.com` (preferred)
- `https://yourdomain.com`

**Example:** `mailto:info@nikplusco.ir`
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
