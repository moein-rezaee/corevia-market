# Push Notification Service (فارسی)

[English](./README.PUSH.md) | [فارسی](./README.PUSH.fa.md)

سرویس Push Notification کاملاً self-hosted بدون وابستگی به Firebase یا سرویس‌های خارجی.

## 🏗️ معماری

```
NotificationService/
├── Domain/
│   ├── Entities/
│   │   ├── PushSubscription.cs          # موجودیت اشتراک
│   │   ├── PushNotificationPayload.cs   # پیلود نوتیفیکیشن
│   │   └── PushNotificationPreferences.cs # تنظیمات کاربر
│   └── Ports/
│       ├── IPushNotificationProvider.cs  # اینترفیس ارسال
│       ├── IPushSubscriptionRepository.cs # ریپو اشتراک
│       └── IPushPreferencesRepository.cs  # ریپو تنظیمات
├── Infrastructure/
│   ├── Push/
│   │   ├── WebPushOptions.cs            # تنظیمات VAPID
│   │   ├── WebPushProvider.cs           # پیاده‌سازی Web Push
│   │   ├── WebPushEncryption.cs         # رمزنگاری RFC 8291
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

### تولید کلید جدید

```bash
cd NotificationService/NotificationService.Api
dotnet run --project Tools/GenerateVapidKeys.cs
```

یا با استفاده از Node.js:
```bash
npx web-push generate-vapid-keys
```

### تنظیم در appsettings.json

```json
{
  "WebPush": {
    "Subject": "mailto:info@nikplusco.ir",
    "PublicKey": "YOUR_VAPID_PUBLIC_KEY",
    "PrivateKey": "YOUR_VAPID_PRIVATE_KEY"
  }
}
```

### متغیرهای محیطی (Docker/Production)

```env
WEBPUSH__SUBJECT=mailto:info@nikplusco.ir
WEBPUSH__PUBLICKEY=BPK...
WEBPUSH__PRIVATEKEY=YOUR_PRIVATE_KEY
```

## 📡 API Endpoints

### GET /v1/api/push/vapid-public-key
دریافت کلید عمومی VAPID برای اشتراک کلاینت.

**Response:**
```json
{
  "publicKey": "BPK..."
}
```

### POST /v1/api/push/subscribe
ثبت اشتراک جدید.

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
  "message": "اشتراک با موفقیت ثبت شد",
  "subscriptionId": "..."
}
```

### POST /v1/api/push/unsubscribe
لغو اشتراک.

**Request:**
```json
{
  "endpoint": "https://fcm.googleapis.com/fcm/send/..."
}
```

### POST /v1/api/push/send (Authenticated)
ارسال نوتیفیکیشن.

**Request:**
```json
{
  "userId": "...",      // ارسال به کاربر خاص
  "broadcast": false,   // یا broadcast به همه
  "title": "عنوان",
  "body": "متن پیام",
  "url": "/orders/123",
  "icon": "/icons/icon-192x192.svg",
  "image": "https://...",
  "category": "orders",
  "actions": [
    {
      "action": "view",
      "title": "مشاهده"
    }
  ]
}
```

### GET /v1/api/push/preferences/{userId}
دریافت تنظیمات کاربر.

### PUT /v1/api/push/preferences/{userId}
بروزرسانی تنظیمات.

**Request:**
```json
{
  "orders": true,
  "discounts": true,
  "stock": false,
  "news": false
}
```

## 🔧 استفاده در کد

### ارسال به کاربر خاص

```csharp
// در Controller یا Service
var result = await _mediator.Send(new SendPushCommand
{
    UserId = userId,
    Title = "سفارش شما ثبت شد",
    Body = "سفارش #1234 با موفقیت ثبت شد",
    Url = "/orders/1234",
    Category = "orders"
});
```

### Broadcast به همه

```csharp
var result = await _mediator.Send(new SendPushCommand
{
    Broadcast = true,
    Title = "تخفیف ویژه!",
    Body = "50% تخفیف روی تمام محصولات",
    Url = "/products",
    Category = "discounts"
});
```

### استفاده مستقیم از Provider

```csharp
// Inject IPushNotificationProvider
await _pushProvider.SendToUserAsync(userId, new PushNotificationPayload
{
    Title = "نوتیفیکیشن",
    Body = "متن",
    Url = "/path"
});
```

## 📱 پشتیبانی مرورگرها

| Browser | Desktop | Mobile |
|---------|---------|--------|
| Chrome | ✅ | ✅ |
| Firefox | ✅ | ✅ |
| Edge | ✅ | ✅ |
| Safari | ✅ (16.4+) | ✅ (iOS 16.4+) |
| Opera | ✅ | ✅ |

## 🔒 امنیت

- **VAPID**: احراز هویت سرور با استاندارد RFC 8292
- **رمزنگاری**: AES-128-GCM طبق RFC 8291
- **ECDH**: تبادل کلید امن با P-256 curve
- **کلید خصوصی**: هرگز به کلاینت ارسال نمی‌شود

## 🚀 Production Checklist

- [ ] کلیدهای VAPID تولید شده
- [ ] کلید خصوصی در محیط امن ذخیره شده
- [ ] کلید عمومی در frontend تنظیم شده
- [ ] HTTPS فعال است
- [ ] Repository ها به دیتابیس متصل شده (نه In-Memory)
- [ ] Rate limiting فعال است
- [ ] Monitoring و logging فعال است

## 📊 Monitoring

```csharp
// Metrics to track:
// - push_notifications_sent_total
// - push_notifications_failed_total
// - push_subscriptions_active
// - push_subscriptions_expired
```

## 🔄 Migration از In-Memory به Database

برای Production، Repository های In-Memory را با پیاده‌سازی EF Core جایگزین کنید:

```csharp
// در Program.cs
builder.Services.AddScoped<IPushSubscriptionRepository, EfPushSubscriptionRepository>();
builder.Services.AddScoped<IPushPreferencesRepository, EfPushPreferencesRepository>();
```

## 📝 License

Private - نیک پلاس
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