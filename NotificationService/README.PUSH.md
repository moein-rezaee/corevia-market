[فارسی](./README.PUSH.fa.md)

# Push Notification Service


```
NotificationService/
├── Domain/
│   ├── Entities/
│   └── Ports/
├── Infrastructure/
│   ├── Push/
│   │   └── VapidHelper.cs               # VAPID JWT & Keys
│   └── Repositories/
│       ├── InMemoryPushSubscriptionRepository.cs
│       └── InMemoryPushPreferencesRepository.cs
├── Application/
│   └── Features/Push/
│       ├── SubscribePushCommand.cs
│       ├── UnsubscribePushCommand.cs
│       ├── SendPushCommand.cs
│       ├── UpdatePreferencesCommand.cs
│       └── GetPreferencesQuery.cs
└── Api/
    └── Controllers/
        └── PushController.cs            # REST API
```

## 🔐 VAPID Keys


```bash
cd NotificationService/NotificationService.Api
dotnet run --project Tools/GenerateVapidKeys.cs
```

```bash
npx web-push generate-vapid-keys
```


```json
{
  "WebPush": {
    "Subject": "mailto:info@nikplusco.ir",
    "PublicKey": "YOUR_VAPID_PUBLIC_KEY",
    "PrivateKey": "YOUR_VAPID_PRIVATE_KEY"
  }
}
```


```env
WEBPUSH__SUBJECT=mailto:info@nikplusco.ir
WEBPUSH__PUBLICKEY=BPK...
WEBPUSH__PRIVATEKEY=YOUR_PRIVATE_KEY
```

## 📡 API Endpoints

### GET /v1/api/push/vapid-public-key

**Response:**
```json
{
  "publicKey": "BPK..."
}
```

### POST /v1/api/push/subscribe

**Request:**
```json
{
  "endpoint": "https://fcm.googleapis.com/fcm/send/...",
  "keys": {
    "p256dh": "...",
    "auth": "..."
  },
  "platform": "web",
  "userId": "00000000-0000-0000-0000-000000000000" // optional
}
```

**Response:**
```json
{
  "success": true,
  "subscriptionId": "..."
}
```

### POST /v1/api/push/unsubscribe

**Request:**
```json
{
  "endpoint": "https://fcm.googleapis.com/fcm/send/..."
}
```

### POST /v1/api/push/send (Authenticated)

**Request:**
```json
{
  "url": "/orders/123",
  "icon": "/icons/icon-192x192.svg",
  "image": "https://...",
  "category": "orders",
  "actions": [
    {
      "action": "view",
    }
  ]
}
```

### GET /v1/api/push/preferences/{userId}

### PUT /v1/api/push/preferences/{userId}

**Request:**
```json
{
  "orders": true,
  "discounts": true,
  "stock": false,
  "news": false
}
```


```csharp
var result = await _mediator.Send(new SendPushCommand
{
    UserId = userId,
    Url = "/orders/1234",
    Category = "orders"
});
```


```csharp
var result = await _mediator.Send(new SendPushCommand
{
    Broadcast = true,
    Url = "/products",
    Category = "discounts"
});
```


```csharp
// Inject IPushNotificationProvider
await _pushProvider.SendToUserAsync(userId, new PushNotificationPayload
{
    Url = "/path"
});
```


| Browser | Desktop | Mobile |
|---------|---------|--------|
| Chrome | ✅ | ✅ |
| Firefox | ✅ | ✅ |
| Edge | ✅ | ✅ |
| Safari | ✅ (16.4+) | ✅ (iOS 16.4+) |
| Opera | ✅ | ✅ |


## 🚀 Production Checklist


## 📊 Monitoring

```csharp
// Metrics to track:
// - push_notifications_sent_total
// - push_notifications_failed_total
// - push_subscriptions_active
// - push_subscriptions_expired
```


```csharp
builder.Services.AddScoped<IPushSubscriptionRepository, EfPushSubscriptionRepository>();
builder.Services.AddScoped<IPushPreferencesRepository, EfPushPreferencesRepository>();
```

## 📝 License
