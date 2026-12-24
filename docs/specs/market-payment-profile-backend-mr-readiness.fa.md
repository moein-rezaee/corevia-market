[English](./market-payment-profile-backend-mr-readiness.md) | [Roadmap](../roadmaps/services/market-payment-profile-delivery-roadmap.fa.md)

# گزارش آمادگی MR بک‌اند پرداخت/پروفایل مارکت

## Purpose
این گزارش evidence فاز ۲ roadmap تحویل پرداخت/پروفایل است. هدف فاز، build/test هدفمند، source review، diff/secret review و تعیین آمادگی MR بک‌اند بود. هیچ MR mutation، push، merge، publish، deploy یا تغییر خارجی انجام نشده است.

## Execution
- Pattern: `roadmap-phase.execute`
- Phase: `Phase 2 - Backend MR Readiness`
- Approval run id: `20260618-135752-0d7f57e30b`
- Date: 2026-06-18
- Scope: `BasketService`, `OrderService`, `PaymentService`, `InvoiceService`, `CustomerService`, `IdentityService`, `OTPService`, `NotificationService`

## Build and Test Evidence
Test project مستقل برای سرویس‌های هدفمند پیدا نشد؛ بنابراین validation اجرایی با build هدفمند APIها انجام شد.

نکته محیطی: اجرای پیش‌فرض `dotnet build ... --no-restore` برای چند API بعد از حدود ۵ دقیقه با `Build FAILED` اما بدون error/warning diagnostic برگشت. اجرای پایدار با `UseSharedCompilation=false` و `maxcpucount=1` پاس شد؛ بنابراین نتیجه قابل اتکا بر اساس فرمان‌های زیر ثبت می‌شود.

| Service | Command | Result |
| --- | --- | --- |
| BasketService | `dotnet build BasketService/BasketService.Api/BasketService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 2 warnings |
| OrderService | `dotnet build OrderService/OrderService.Api/OrderService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 3 warnings |
| PaymentService | `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 1 warning |
| InvoiceService | `dotnet build InvoiceService/InvoiceService.Api/InvoiceService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 5 warnings |
| CustomerService | `dotnet build CustomerService/CustomerService.Api/CustomerService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 1 warning |
| IdentityService | `dotnet build IdentityService/IdentityService.Api/IdentityService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 0 warnings |
| OTPService | `dotnet build OTPService/OTPService.Api/OTPService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 0 warnings |
| NotificationService | `dotnet build NotificationService/NotificationService.Api/NotificationService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1` | pass, 1 warning |

Warningها compile را fail نکردند و عمدتاً nullable/obsolete/async بدون await در کد موجود هستند. هیچ test project هدفمند با pattern `*Test*.csproj` یا `*.Tests.csproj` پیدا نشد.

## Source Review Summary
Checkout:
- `BasketService.Api.Controllers.MeController.Checkout` user id و phone claim را می‌گیرد و delivery/payment/return/callback را به command منتقل می‌کند.
- `CheckoutBasketCommandHandler` rule ترکیب Decapost پس‌کرایه و payment method را enforce می‌کند، customer/address را self-heal می‌کند، duplicate basket item را block می‌کند و checkout مهمان را نمی‌پذیرد.
- Basket payment method validation enum-based است.

Wallet top-up:
- `PaymentController.StartWalletTopUp` از `PaymentSelf` محافظت می‌شود و `StartWalletTopUpRequest` را به command تبدیل می‌کند.
- `StartWalletTopUpCommandHandler` phone، confirmation، amount range و provider را validate می‌کند و قبل از payment redirect سفارش top-up را از OrderService می‌سازد.
- `OrderController.CreateWalletTopUp` با policy `OrderServiceAccess` محافظت می‌شود و `CreateWalletTopUpOrderCommandHandler` customer/catalog defaults را resolve کرده و quotation/order آنلاین می‌سازد.

Payment result, receipt and notification:
- `VerifyPaymentCommandHandler` payment owner را برای user-facing verify کنترل می‌کند، برای success وضعیت order را confirmed می‌کند، invoice و receipt می‌سازد، و SMS success را فقط بعد از receipt attempt می‌کند.
- failure بانک، order را به `PaymentFailed` می‌برد و payment را failed نگه می‌دارد.
- retry/reconciliation سبک از مسیر verify مجدد برای paymentهای succeeded با orchestration ناقص پشتیبانی می‌شود.

Signup/profile:
- `CustomerService.Api.Controllers.MeController` profile status، signup با phone verified و update profile را expose می‌کند.
- update profile تغییر `CustomerType` را با error `customer_type_immutable` رد می‌کند.
- `SignupRealCustomerProfileCommandHandler` phone را normalize می‌کند، duplicate customer/national id را کنترل می‌کند، city/province را validate می‌کند، customer حقیقی و address اولیه را می‌سازد.

Identity seed/runtime:
- `IdentityService.Api/appsettings.json` scopeهای `order.write` و `notification.send` را برای `payment-service` اضافه کرده است.
- گزارش runtime reconciliation قبلی، mapping Consul/Vault و seed alignment را ثبت کرده است.

## Diff and Secret Review
- `git diff --check origin/develop...HEAD -- BasketService OrderService PaymentService InvoiceService CustomerService IdentityService OTPService NotificationService Gateway shared`: pass.
- diff backend هدفمند شامل 70 فایل است.
- secret scan محدود به diff برای secret/password/token خام: pass.
- `PaymentService.Api/.env` و `.env.example` مقدارهای runtime را خالی کرده‌اند و secret مشخصی در diff جدید اضافه نشده است.
- secretهای نمونه/قدیمی در برخی docs خارج از diff این feature وجود دارند؛ این‌ها regression فاز ۲ نیستند، اما برای cleanup سراسری repo باید جداگانه رسیدگی شوند.

## Defects
| ID | Severity | Area | Status | Owner | Description | Required action |
| --- | --- | --- | --- | --- | --- | --- |
| BE-MR-001 | Blocker | OrderService wallet top-up idempotency | Closed in source; runtime readback gate remains before deploy | Backend/Platform | dedup سفارش top-up فقط در حافظه process نگهداری می‌شد. با restart یا اجرای چند instance، `TopUpIntentId` تکراری می‌توانست order/quotation جدید بسازد. مسیر فعلی مارکت `SepidarRest` است، پس fix نباید به SepidarDB متکی باشد. | فاز ۳ مسیر in-memory top-up dedup را با idempotency از طریق shared `CacheService` جایگزین کرد. `ICacheService.TrySetAsync<T>` هم در Market shared CacheService و هم در Corevia Kit Cache اضافه شد؛ Redis آن را با `SET NX` و TTL پیاده می‌کند. OrderService فقط abstraction کش مشترک را مصرف می‌کند، state حداقلی و غیر secret intent را نگه می‌دارد و load config را از مسیر `AddConfigLoaderExtension(...)` حفظ می‌کند. provisioning/readback عملیاتی Consul/Vault قبل از deploy همچنان gate جداست چون mutation خارجی در این فاز تایید نشده بود. |
| BE-MR-002 | Medium | Build command ergonomics | Open | Backend/DevEx | `dotnet build --no-restore` با تنظیم پیش‌فرض در این محیط hang-like شده و بعد از حدود ۵ دقیقه بدون diagnostic fail می‌شود. | در MR checklist فرمان پایدار `/p:UseSharedCompilation=false /m:1` ثبت شود یا علت MSBuild shared compilation/concurrency جداگانه رفع شود. |

## Required Fix Architecture
- مسیر معتبر مارکت برای order creation فعلاً `SepidarRest` است؛ SepidarDB نباید مبنای fix این blocker باشد.
- استفاده مستقیم از Redis client داخل OrderService مجاز نیست؛ abstraction رسمی باید از `shared/CacheService` مصرف شود.
- `ICacheService` اکنون `TrySetAsync<T>` را برای create-if-absent بدون race ارائه می‌کند. Redis آن را با `SET NX` و TTL پیاده می‌کند. Memory implementation فقط parity برای local/test است و برای runtime چند-instance قابل قبول نیست.
- مقدار cache فقط state حداقلی غیر secret را نگه می‌دارد: `TopUpIntentId`, `UserId`, `Amount`, `Status`, `CreatedAt` و بعد از completion مقدار `Order`. phone در cache ذخیره نمی‌شود.
- کلید cache برابر `order:wallet-topup:intent:{TopUpIntentId}` است و TTL از `Order:WalletTopUp:IdempotencyTtlMinutes` قابل config است.
- OrderService باید قبل از options binding و service registration وابسته به config، `AddConfigLoaderExtension(...)` را اجرا کند. این در `OrderService.Api/Program.cs` وجود دارد و باید حفظ شود.
- configهای غیرحساس مانند `Cache:DefaultProvider`, `Cache:Providers:Redis:Host`, `Cache:Providers:Redis:Port`, `Cache:Providers:Redis:DefaultDatabase`, و `Order:WalletTopUp:IdempotencyTtlMinutes` باید از Consul خوانده شوند و appsettings/env فقط fallback باشند.
- secretهای Redis/cache مانند `REDIS_PASSWORD` یا معادل `Cache:Providers:Redis:Password` باید از Vault خوانده شوند. اگر در Consul/Vault مشتری وجود ندارند، قبل از deploy/test با approval جدا provision و readback شوند.
- verification fix باید هم build را پاس کند و هم source review نشان دهد هیچ مسیر direct Redis/StackExchange.Redis در OrderService اضافه نشده و مصرف از shared CacheService است.

## Phase 3 Fix Evidence - 2026-06-18
- Market shared CacheService: `ICacheService.TrySetAsync<T>` اضافه شد؛ Redis provider از `StringSetAsync(..., When.NotExists)` با TTL استفاده می‌کند؛ Memory provider فقط parity درون‌پردازه‌ای برای local/test دارد.
- Corevia Kit Cache: contract متناظر `TrySetAsync<T>` و رفتار Redis/Memory اضافه شد تا از drift با shared extension مارکت جلوگیری شود.
- handler افزایش اعتبار کیف پول در OrderService قبل از ساخت order/quotation در مسیر SepidarRest، کلید `order:wallet-topup:intent:{TopUpIntentId}` را از طریق shared `ICacheService.TrySetAsync` claim می‌کند.
- retryهای هم‌زمان برای همان intent از cache مشترک poll/read می‌کنند و `OrderDto` کامل‌شده را برمی‌گردانند؛ استفاده دوباره از همان `TopUpIntentId` با user یا amount متفاوت conflict می‌دهد و order جدید نمی‌سازد.
- اگر ساخت order قبل از ایجاد order در SepidarRest شکست بخورد claim حذف می‌شود تا retry معتبر ممکن باشد. اگر order ساخته شده باشد ولی نوشتن completion در cache شکست بخورد، claim عمداً نگه داشته می‌شود تا duplicate فوری ایجاد نشود.
- `OrderService.Api/Program.cs` همچنان `AddConfigLoaderExtension(...)` را قبل از bind شدن `WalletTopUpIdempotencyOptions` و registration کش اجرا می‌کند.
- appsettings فقط fallback غیرحساس برای `Order:WalletTopUp:{IdempotencyTtlMinutes,PendingWaitMilliseconds,PendingPollMilliseconds}` دارد. provisioning/readback runtime به‌صورت Consul-first برای این keyها و Vault-first برای secretهای Redis/cache، gate جدا قبل از deploy است.
- source review: فرمان `rg -n "StackExchange.Redis|ConnectionMultiplexer|IDatabase" OrderService -S` هیچ match نداشت.
- buildها پاس شدند:
  - `dotnet build OrderService/OrderService.Api/OrderService.Api.csproj /p:UseSharedCompilation=false /m:1`
  - `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj /p:UseSharedCompilation=false /m:1`
  - `dotnet build shared/CacheService/CacheService.csproj /p:UseSharedCompilation=false /m:1`
  - `dotnet build packages/Cache/Corevia.Kit.Cache.Abstractions/Corevia.Kit.Cache.Abstractions.csproj /p:UseSharedCompilation=false /m:1`
  - `dotnet build packages/Cache/Corevia.Kit.Cache.Providers.Redis/Corevia.Kit.Cache.Providers.Redis.csproj /p:UseSharedCompilation=false /m:1`
  - `dotnet build packages/Cache/Corevia.Kit.Cache.Providers.Memory/Corevia.Kit.Cache.Providers.Memory.csproj /p:UseSharedCompilation=false /m:1`

## MR Plan
MR mutation در این فاز تایید نشده است. بعد از رفع `BE-MR-001` طبق معماری بالا، command plan پیشنهادی:
```sh
git -C corevia-market status --short --branch
git -C corevia-market diff --check origin/develop...HEAD -- BasketService OrderService PaymentService InvoiceService CustomerService IdentityService OTPService NotificationService Gateway shared
dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1
dotnet build OrderService/OrderService.Api/OrderService.Api.csproj --no-restore -v:minimal /p:UseSharedCompilation=false /m:1
```

ساخت یا update MR در GitLab فقط با approval جدا انجام شود.

## Acceptance Result
- readiness assessment بک‌اند کامل شد، اما MR هنوز آماده review نیست؛ blocker `BE-MR-001` برای رفع در Phase 3 ثبت شد.
- همه تست‌های اجراشده و اجرا نشده evidence داشته باشند: pass.
- هیچ secret خامی در diff backend وجود نداشته باشد: pass.

## Change Log
- 2026-06-18: نتیجه Phase 2 از fail ساده به readiness assessment کامل با blocker منتقل‌شده به Phase 3 اصلاح شد.
- 2026-06-18: ثبت build/source/secret review فاز ۲ و blocker idempotency افزایش اعتبار.
