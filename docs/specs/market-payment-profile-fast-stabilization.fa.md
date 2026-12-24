[English](./market-payment-profile-fast-stabilization.md)

# تثبیت سریع port و workflow پرداخت/پروفایل مارکت

## Purpose
این spec فاز 2A roadmap پرداخت، پروفایل و ثبت‌نام مارکت را می‌بندد. هدف این فاز freeze کردن couplingهای لازم برای مسیر سریع، تعریف port/adapter حداقلی، و ثبت debtهایی است که باید در roadmap ماژول‌فرست تمیز شوند.

## Scope
- داخل scope: checkout پرداخت آنلاین، افزایش اعتبار، invoice/receipt، OTP notification و profile/signup در حد contract و workflow.
- خارج از scope: تغییر runtime code، فعال‌سازی checkout آنلاین، ساخت سرویس orchestration مستقل، refactor کامل ApiExposer، حذف `shared/*`، یا تغییر provider/deploy خارجی.

## Source Review
- `BasketService.Infrastructure/DependencyInjection.cs:84` تا `:96` وابستگی‌های Order و Payment را با `IServiceDiscoveryService` resolve می‌کند و adapterهای HTTP را پشت `IOrderService` و `IPaymentService` ثبت می‌کند.
- `BasketService.Domain/Ports/IOrderService.cs` و `IPaymentService.cs` portهای فعلی checkout را نگه می‌دارند؛ این فاز فقط استفاده از همین مرز را برای مسیر سریع مجاز می‌کند.
- `BasketService.Infrastructure/ExternalServices/OrderServiceClient.cs:64` و `PaymentServiceClient.cs:61` endpointهای HTTP فعلی را داخل Infrastructure می‌سازند، نه داخل handlerهای application.
- `PaymentService.Infrastructure/DependencyInjection.cs:32` تا `:50` adapterهای HTTP برای Invoice و Order را با discovery و M2M auth ثبت می‌کند.
- `PaymentService.Domain/Ports/IInvoiceServiceClient.cs` امروز فقط `CreateInvoiceBasedOnQuotationAsync` دارد؛ receipt هنوز port/adapter جدا ندارد و باید در Phase 3/4 اضافه شود.
- `PaymentService.Infrastructure/ServiceClients/InvoiceServiceClient.cs:21` تا `:43` فقط invoice را می‌سازد و `ReceiptController` فعلی را صدا نمی‌زند.
- `IdentityService.Application/Features/Identity/Commands/Verify/VerifyCommandHandler.cs:28` برای verify OTP از `IOtpClient` استفاده می‌کند و HTTP detail در application نیست.
- `IdentityService.Infrastructure/DependencyInjection.cs` و `OtpHttpClient` adapter موقت Identity -> OTP را نگه می‌دارند.
- `OTPService.Infrastructure/Notification/NotificationHttpClient.cs:39` تا `:66` endpoint Notification را از discovery یا fallback سازگار resolve می‌کند و `:122` پیامک را از مسیر NotificationService می‌فرستد.

## Fast-Path Coupling Freeze
- coupling جدید مستقیم به URL، `IServiceDiscoveryService`، `HttpClient` یا DTO implementation سرویس دیگر نباید وارد domain/application شود.
- مسیر سریع می‌تواند adapterهای HTTP موجود را در Infrastructure نگه دارد، اما application/domain فقط portهای نام‌گذاری‌شده بر اساس capability را ببیند.
- `BasketService` فعلاً مالک workflow checkout باقی می‌ماند: validate basket، create/reuse order، start payment و redirect.
- `PaymentService` فعلاً مالک result workflow باقی می‌ماند: verify gateway result، update order، create invoice، و در فازهای بعد create receipt.
- `IdentityService` فعلاً OTP verify را پشت `IOtpClient` نگه می‌دارد و signup/profile completion را با Customer contract فاز 5 تکمیل می‌کند.
- `OTPService` فعلاً notification را پشت `INotificationClient` نگه می‌دارد؛ متن و زمان ارسال success payment در Phase 6 نهایی می‌شود.

## Minimal Ports
| Capability | Consumer | Fast-path port | Current adapter | Phase note |
| --- | --- | --- | --- | --- |
| Create/reuse checkout order | BasketService | `IOrderService.CreateOrderAsync` | `BasketService.Infrastructure.ExternalServices.OrderServiceClient` | موجود؛ durable idempotency هنوز Phase 3 است. |
| Start checkout payment | BasketService | `IPaymentService.StartPaymentAsync` | `BasketService.Infrastructure.ExternalServices.PaymentServiceClient` | موجود؛ باید intent باز را در Phase 3 کنترل کند. |
| Update/read order after result | PaymentService | `IOrderServiceClient` | `PaymentService.Infrastructure.ServiceClients.OrderServiceClient` | موجود؛ naming در module-first roadmap تمیز می‌شود. |
| Create invoice | PaymentService | `IInvoiceServiceClient.CreateInvoiceBasedOnQuotationAsync` | `PaymentService.Infrastructure.ServiceClients.InvoiceServiceClient` | موجود؛ receipt gap باقی است. |
| Create receipt | PaymentService | `IReceiptServiceClient` یا extension روی invoice port | ندارد | Phase 3/4 باید request جدا به InvoiceService اضافه کند. |
| Verify OTP | IdentityService | `IOtpClient` | `IdentityService.Infrastructure.Otp.OtpHttpClient` | موجود؛ signup unknown-user در Phase 5 contract می‌گیرد. |
| Send OTP SMS | OTPService | `INotificationClient.SendSmsAsync` | `OTPService.Infrastructure.Notification.NotificationHttpClient` | موجود؛ success SMS policy در Phase 6 جداست. |
| Profile/customer lookup and update | Identity/UI composition | Customer/profile port | جزئی/پراکنده | Phase 5 باید contract صریح Customer/Identity را ثبت کند. |

## Lightweight Workflow
Checkout:
1. `BasketService` basket را validate و lock می‌کند.
2. `BasketService` از طریق `IOrderService` order را قبل از redirect می‌سازد یا reuse می‌کند.
3. `BasketService` از طریق `IPaymentService` payment را start می‌کند و فقط بعد از redirect URL معتبر پاسخ می‌دهد.
4. `PaymentService` callback/verify را idempotent می‌کند، order را به terminal business state می‌برد، invoice را می‌سازد، و receipt را در Phase 3 به request جدا اضافه می‌کند.

Top-up:
1. profile amount و confirm در Phase 4 validate می‌شود.
2. top-up یک business key مستقل از basket می‌گیرد.
3. همان rule order-before-payment استفاده می‌شود، اما request order نباید item/stock/delivery assumption اجباری داشته باشد.
4. Payment result همان ترتیب invoice سپس receipt و همان policy عدم fail کردن پرداخت موفق به خاطر downstream failure را نگه می‌دارد.

Signup/Profile:
1. Identity OTP را verify می‌کند.
2. اگر phone پروفایل کامل ندارد، کاربر به signup natural-person هدایت می‌شود.
3. Customer/Profile contract در Phase 5 نوع شخص را display-only و immutable نگه می‌دارد.

## Debt Register
| Debt | Kept for fast path | Cleanup roadmap |
| --- | --- | --- |
| portهای فعلی در بعضی سرویس‌ها زیر `Domain.Ports` هستند و contract package مستقل ندارند. | بله | [Market Module-First Communication Roadmap](../roadmaps/services/market-module-first-communication-roadmap.fa.md) Phase 3 |
| adapterهای HTTP هنوز داخل monorepo و وابسته به `shared/*` هستند. | بله | module-first Phase 4 و Phase 7 |
| `PaymentService` receipt port/adapter ندارد. | خیر، implementation Phase 3/4 باید اضافه کند | payment roadmap Phase 3/4 |
| durable payment intent idempotency برای restart/multi-device کامل نیست. | بله، limitation ثبت شد | payment roadmap Phase 3/4 |
| top-up هنوز contract OrderService مستقل از basket/item ندارد. | بله | payment roadmap Phase 4 و module-first Phase 3 |
| Customer/Profile contract برای signup unknown-user هنوز نهایی نیست. | بله | payment roadmap Phase 5 |
| success SMS برای order/top-up هنوز trigger policy نهایی ندارد. | بله | payment roadmap Phase 6 و module-first Phase 6 |

## Acceptance
- source review نشان داد URL/service discovery فعلی در adapterهای Infrastructure متمرکز است و این فاز coupling جدیدی در domain/application اضافه نکرد.
- مسیر سریع با portهای فعلی می‌تواند Phase 3 و Phase 4 را شروع کند، به شرط اینکه receipt و top-up-specific contract در همان فازها اضافه شوند.
- همه موارد موقت در debt register ثبت و به roadmap ماژول‌فرست لینک شده‌اند.

## Verification
- `rg` و source review محدود روی BasketService، PaymentService، IdentityService و OTPService انجام شد.
- runtime code در Phase 2A تغییر نکرد.
- `corevia-standards/bin/corevia-run validate --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-roadmap-phase.values.yaml`
- `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-roadmap-phase.values.yaml`

## Change Log
- 2026-06-16: spec تثبیت سریع port/adapter، workflow سبک و debt register فاز 2A اضافه شد.

## Ownership
Product Engineering
