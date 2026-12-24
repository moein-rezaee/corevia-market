[English](./market-payment-shared-discovery-rollout.md) | [Roadmap](../roadmaps/market-payment-profile-roadmap.fa.md)

# رول‌اوت shared ServiceDiscovery برای پرداخت مارکت

## Purpose
تغییر `shared/ServiceDiscoveryExtension` باعث شد همه سرویس‌هایی که build job آن‌ها به `shared/**/*` وابسته است دوباره publish شوند. چون imageها immutable هستند، سرویس‌هایی که در pipeline قبلی با پیام `Bump the service application version before publishing this image` fail شدند باید version source تازه داشته باشند.

## Scope
- ثبت نسخه سرویس‌هایی که برای rollout تغییر shared extension باید دوباره publish شوند.
- ثبت وابستگی به تغییر متناظر در `corevia-kit`.

خارج از scope:
- تغییر کد business flow پرداخت.
- mutation عملیاتی Consul/Vault.

## Prerequisites
- MR قبلی shared ServiceDiscovery در مارکت merge شده باشد.
- pipeline قبلی failهای immutable image را برای سرویس‌های فهرست‌شده نشان داده باشد.

## Configuration
- version source هر سرویس از `.env` و `.csproj` همان API خوانده می‌شود.
- fallback base-url فقط fallback runtime است و جایگزین discovery/catalog resolution نیست.

## نسخه‌های bump شده
- BasketService: `1.1.58`
- CatalogService: `1.2.14`
- CustomerService: `1.3.5`
- Gateway: `1.0.21`
- IdentityService: `1.0.31`
- InvoiceService: `1.0.46`
- OTPService: `2.0.9`
- OrderService: `1.2.15`
- RubikaBotService: `1.0.14`
- SepidarGateway: `1.0.35`

`PaymentService` و `NotificationService` در pipeline قبلی بعد از تغییر shared extension publish شدند؛ این MR آن‌ها را تغییر نمی‌دهد تا build غیرضروری تازه trigger نشود.

## قرارداد
- تغییر متناظر loopback guard در `corevia-kit` باید قبل از تکیه بلندمدت سرویس‌ها به package کیت merge/publish شود.
- اگر Consul برای dependency آدرس `localhost` یا `127.0.0.1` advertise کند، resolver باید آن endpoint را کنار بگذارد و به candidate بعدی یا fallback runtime برود.
- fallback base-url فقط مسیر نجات runtime است؛ source اصلی dependency باید service discovery و resolution درست catalog/service registration باشد.

## Run / Usage
- این spec همراه با roadmap واحد پرداخت برای MR version bump مارکت استفاده می‌شود.
- بعد از merge، deploy باید image tagهای تازه همین سرویس‌ها را publish کند.

## Validation / Verification
- `scripts/docs/enforce-change-policy.sh --ci origin/develop`
- pipeline build/publish سرویس‌های فهرست‌شده بدون خطای immutable image عبور کند.

## Troubleshooting
- اگر دوباره خطای immutable image آمد، همان سرویس هنوز version source تازه ندارد یا pipeline از branch قدیمی اجرا شده است.
- اگر service discovery هنوز loopback داد، registration عملیاتی سرویس در Consul باید اصلاح شود.

## پذیرش
- version gate برای سرویس‌های بالا pass شود.
- documentation/spec gate این spec و roadmap واحد را ببیند.
- بعد از deploy، smoke شارژ کیف پول و خرید آنلاین طبق roadmap واحد انجام شود.

## Change Log
- 2026-07-02: ثبت rollout نسخه سرویس‌های درگیر shared ServiceDiscovery.

## Ownership
Backend Engineering
