[English](./market-payment-profile-checkout-payment.md)

# جریان backend پرداخت checkout مارکت

## Purpose
این spec فاز 3 رودمپ پرداخت/پروفایل مارکت را می‌بندد. این سند پیاده‌سازی backend checkout پرداخت آنلاین، دکاپست پس‌کرایه، result handling قطعی، و ترتیب orchestration فاکتور سپس رسید را ثبت می‌کند.

## Scope
- داخل scope: backend checkout سبد، metadata دکاپست پس‌کرایه، قاعده ثبت سفارش/پیش‌فاکتور قبل از redirect، guard برای intent پرداخت باز، orchestration موفق invoice از روی OrderService و receipt از روی فاکتور ثبت‌شده، وضعیت پرداخت ناموفق، و evidence اعتبارسنجی.
- خارج از scope: افزایش اعتبار، پیامک موفقیت، صفحه نتیجه پرداخت frontend، deploy خارجی، و سرویس orchestration مستقل.

## Prerequisites
- specهای Phase 2 rule مشترک پرداخت و Phase 2A تثبیت سریع پذیرفته شده باشند.
- BasketService، OrderService، PaymentService و InvoiceService از طریق port/adapterهای موجود در دسترس باشند.
- پیکربندی runtime PaymentService بتواند business id حساب بانکی سپیدار را برای ساخت رسید بدهد.

## Contracts
- `BasketService` وقتی delivery method در تنظیمات active باشد، `DeliveryMethodType.CodPost` را به‌عنوان «ارسال با دکاپست - پس‌کرایه» می‌پذیرد. `BaseCost` برابر `0` می‌ماند و هزینه ارسال به checkout اضافه نمی‌شود.
- `BasketService` مقدار `PaymentMethod.Online` را می‌پذیرد و همچنان ترکیب نامعتبر `CodPost + PayInStore` را رد می‌کند.
- `BasketService` سبد را lock می‌کند، سفارش/پیش‌فاکتور `OrderService` را قبل از redirect می‌سازد یا reuse می‌کند، سپس `PaymentService` را start می‌کند و redirect URL درگاه را برمی‌گرداند.
- `PaymentService` برای `orderId + userId` تا وقتی پرداخت در وضعیت `Created` یا `PendingVerification` باشد، intent دوم نمی‌سازد.
- `PaymentService` نتیجه درگاه را verify می‌کند، موفقیت را `Succeeded`، شکست را `Failed` می‌کند، و برای شکست تلاش می‌کند سفارش را `PaymentFailed` کند بدون اینکه سفارش حذف شود.
- در موفقیت، `PaymentService` سفارش را `Confirmed` می‌کند، از `InvoiceService` می‌خواهد فاکتور را بر اساس سفارش/پیش‌فاکتور ثبت‌شده در `OrderService` بسازد، `InvoiceId` ثبت‌شده را checkpoint می‌کند، سپس با یک request جدا به endpoint دریافت رسید `InvoiceService` و بر اساس همان فاکتور رسید می‌سازد.

## Configuration
- ساخت رسید به تنظیم `ReceiptOrchestration:DefaultBankAccountId` در PaymentService نیاز دارد.
- مقدار این تنظیم باید business id سپیدار برای entity `bankAccount` باشد و توسط InvoiceService پذیرفته شود.
- اگر این مقدار تنظیم نشده باشد، پرداخت بانکی موفق fail نمی‌شود، invoice در صورت ساخته‌شدن ذخیره می‌شود، و نقص receipt orchestration برای retry لاگ می‌شود.

## Run / Usage
- callerهای checkout برای دکاپست پس‌کرایه `deliveryMethod = 2` و برای پرداخت آنلاین `paymentMethod = 1` می‌فرستند.
- BasketService سفارش را می‌سازد و PaymentService را start می‌کند؛ caller از redirect URL برگشتی پیروی می‌کند.
- callback/verify در PaymentService orchestration سفارش، فاکتور و رسید را کامل می‌کند.

## State Model
| Step | Owner | State |
| --- | --- | --- |
| اعتبارسنجی سبد | BasketService | فقط سبد `Active` |
| lock checkout | BasketService | `Locked` جلوی دستگاه همزمان را می‌گیرد |
| ثبت سفارش/پیش‌فاکتور | OrderService | سفارش/پیش‌فاکتور قبل از redirect درگاه وجود دارد و منبع ساخت invoice است |
| شروع پرداخت | PaymentService | `Created` سپس `PendingVerification` |
| شروع تکراری | PaymentService | intent باز دوم با `PaymentAlreadyInProgress` رد می‌شود |
| verify موفق | PaymentService | `Succeeded`، سفارش `Confirmed`، فاکتور از روی سفارش/پیش‌فاکتور ساخته می‌شود، سپس رسید از روی فاکتور ثبت‌شده ساخته می‌شود |
| verify ناموفق | PaymentService | `Failed`، تلاش برای `PaymentFailed` کردن سفارش، سفارش در پنل باقی می‌ماند |
| retry verify | PaymentService | state نهایی برگردانده می‌شود؛ invoice/receipt ناقص دوباره تلاش می‌شود |

## Implementation Notes
- coupling مستقیم جدید به URL، service discovery یا HTTP client در domain/application اضافه نشد.
- پشتیبانی receipt با extension روی port موجود InvoiceService و adapter زیرساختی انجام شد؛ invoice و receipt همچنان دو request جدا هستند.
- `Payment.InvoiceId` checkpoint پایدار orchestration باقی می‌ماند. ساخت فاکتور به سفارش/پیش‌فاکتور OrderService تکیه دارد؛ ساخت رسید بعد از ساخت فاکتور و با request جدا به InvoiceService بر اساس همان `InvoiceId` انجام می‌شود و schema ad-hoc به PaymentService اضافه نشده است.
- idempotency durable کامل برای همه edge caseهای restart، provider و retry رسید هنوز در backlog hardening پرداخت و roadmap ماژول‌فرست باقی می‌ماند، اما این فاز ایجاد gateway intent باز تکراری را با state پایدار payment مسدود می‌کند.

## Validation / Verification
- `dotnet build PaymentService/PaymentService.Application/PaymentService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build BasketService/BasketService.Application/BasketService.Application.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build PaymentService/PaymentService.Infrastructure/PaymentService.Infrastructure.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`
- `dotnet build BasketService/BasketService.Api/BasketService.Api.csproj --no-restore -maxcpucount:1 -p:UseSharedCompilation=false -nodeReuse:false -v:minimal`

## Evidence
- [گزارش تست backend پرداخت checkout](./market-payment-profile-checkout-payment-test-report.fa.md)
- ارجاع کد: handlerهای checkout/payment-method در BasketService، handlerهای start/verify در PaymentService، client مربوط به InvoiceService، و persistence PostgreSQL در PaymentService.

## Troubleshooting
- `PaymentAlreadyInProgress`: به‌جای ساخت redirect جدید، state سفارش/پرداخت فعلی refresh شود.
- رسید ساخته نشده: مقدار `ReceiptOrchestration:DefaultBankAccountId` یا `PAYMENT_RECEIPT_BANK_ACCOUNT_ID` با business id معتبر حساب بانکی سپیدار بررسی شود.
- پرداخت ناموفق ولی سفارش موجود است: از audit trail سفارش/پرداخت استفاده شود؛ باقی‌ماندن سفارش عمدی است.

## Change Log
- 2026-06-29: وابستگی داده‌ای checkout صریح شد: فاکتور از روی سفارش/پیش‌فاکتور OrderService ساخته می‌شود و receipt بعد از ثبت invoice بر اساس همان فاکتور فراخوانی می‌شود.
- 2026-06-16: contract، state model، نکته تنظیمات و evidence اعتبارسنجی backend پرداخت checkout فاز 3 اضافه شد.

## Ownership
Product Engineering
