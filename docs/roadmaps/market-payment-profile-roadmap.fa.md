[English](./market-payment-profile-roadmap.md) | [Parent](./payment-platform-roadmap.fa.md)

# رودمپ یکپارچه پرداخت مارکت و UI نیک‌پلاس

## Purpose
این roadmap منبع واحد کارهای پرداخت مارکت و UI نیک‌پلاس است تا backend، frontend، پیامک، فاکتور، رسید و مانده حساب از هم جدا مستند نشوند.

## Scope
- شارژ کیف پول، خرید آنلاین، ثبت رسید دریافت، ثبت فاکتور، پیامک موفقیت و refresh read-only مانده حساب.
- UI نتیجه پرداخت، نمای کلی حساب، کیف پول، فهرست فاکتورها و پیش‌فاکتورها.
- rollout تغییر shared ServiceDiscovery و نسخه سرویس‌های backend درگیر.

خارج از scope:
- تغییر مستقیم حسابداری مانده حساب؛ مارکت فقط read-side را تازه می‌خواند.
- تغییر production Consul/Vault بدون gate عملیاتی جدا.

## Prerequisites
- MRهای backend، frontend و kit باید از `develop` بدون conflict باشند.
- templateهای پیامک `206405` و `180507` در پنل پیامک آماده باشند.

## Configuration
- roadmap اجرایی از `.corevia/operations/market-payment-profile-roadmap.values.yaml` و `.corevia/operations/market-payment-profile-roadmap-phase.values.yaml` استفاده می‌کند.
- SMS و discovery باید از Consul/Vault/runtime خوانده شوند و مقدار ثابت جایگزین catalog/service resolution نشود.

## Definition of Done
- شارژ کیف پول بعد از پرداخت موفق هیچ سفارش، پیش‌فاکتور یا فاکتور نمی‌سازد؛ فقط رسید دریافت مستقل در InvoiceService ثبت می‌شود، پیامک رسید با template `206405` ارسال می‌شود، و مانده حساب فقط از read-side دوباره خوانده و در UI تازه نمایش داده می‌شود.
- خرید آنلاین محصول قبل از درگاه در OrderService پیش‌فاکتور/سفارش دارد؛ بعد از پرداخت موفق ابتدا رسید دریافت مستقل ثبت می‌شود، سپس فاکتور از همان پیش‌فاکتور ساخته می‌شود، پیامک فاکتور با template `180507` ارسال می‌شود، و مانده حساب فقط read-only refresh می‌شود.
- PaymentService برای BusinessId و PolicyId از قاعده shared extension و resolution کاتالوگ استفاده می‌کند و مقدار ثابت جایگزین resolution نمی‌شود.
- تغییر `shared/ServiceDiscoveryExtension` در repo مارکت با تغییر متناظر در `corevia-kit` همسان است و سرویس‌های درگیر نسخه publish جدید دارند.
- صفحه نتیجه پرداخت پیام داخلی یا مبهم ندارد و لینک‌های پایین به مقصد واقعی در نمایه کاربری، فاکتور، پیش‌فاکتور و لیست‌ها می‌روند.
- نمایه کاربری بعد از برگشت پرداخت، مانده حساب، فاکتورها و پیش‌فاکتورها را تازه می‌خواند؛ مانده مثبت سبز، منفی قرمز و خنثی neutral است.
- لیست فاکتورهای ثبت‌شده مثل پیش‌فاکتورها صفحه‌بندی‌شده است، با تم سبز نمایش داده می‌شود، و فاکتورهای مرجوعی و تراکنش‌های مالی در تب‌های کاربر hide هستند.
- ویرایش اطلاعات حساب کاربری خطای فارسی قابل فهم نمایش می‌دهد.
- MRهای backend و frontend از gateهای version و documentation/spec عبور می‌کنند و conflict باز ندارند.

## فلوهای قطعی

### شارژ کیف پول
1. UI فقط مبلغ تاییدشده، provider، returnUrl و callbackUrl را به PaymentService می‌فرستد.
2. PaymentService پرداخت را شروع می‌کند و کاربر به درگاه می‌رود.
3. در برگشت موفق، PaymentService رسید دریافت مستقل را در InvoiceService ثبت می‌کند.
4. پیامک template `206405` با مبلغ ثبت‌شده و مانده حساب read-only ارسال می‌شود.
5. UI با `paymentId` مانده حساب و لیست‌های مرتبط را refresh می‌کند.

### خرید آنلاین محصول
1. Basket/Order قبل از درگاه سفارش/پیش‌فاکتور را در OrderService ثبت می‌کند.
2. PaymentService پرداخت آن سفارش را شروع می‌کند.
3. در برگشت موفق، ابتدا رسید دریافت مستقل در InvoiceService ثبت می‌شود.
4. سپس فاکتور از روی همان پیش‌فاکتور/سفارش ثبت‌شده ساخته می‌شود.
5. فقط پیامک ثبت فاکتور با template `180507` ارسال می‌شود.
6. UI فاکتور ثبت‌شده، پیش‌فاکتور و مانده حساب را refresh و لینک‌پذیر نمایش می‌دهد.

## انجام‌شده
- [x] تفکیک flow شارژ کیف پول از flow خرید آنلاین: کیف پول بدون Order/Invoice و خرید آنلاین با Order/Proforma.
- [x] ترتیب backend خرید آنلاین به `Receipt -> Invoice` اصلاح شد.
- [x] ارسال SMS تفکیک شد: شارژ کیف پول فقط رسید، خرید آنلاین فقط فاکتور.
- [x] خطای SMS و refresh مانده از تکمیل receipt/invoice جدا شد تا پرداخت موفق بلاتکلیف نشود.
- [x] منبع مانده حساب backend و SMS به `AccountingRemainder -> RemainderWithoutCheque -> CreditRemainder -> 0` اصلاح شد.
- [x] description رسید مستقل فارسی شد و شماره draft رسید bounded و پایدار است.
- [x] UI مانده حساب را با همان قاعده backend می‌خواند و برای مثبت/منفی/خنثی theme جدا دارد.
- [x] متن‌های داخلی نتیجه پرداخت حذف شد و کارت‌های نتیجه پرداخت به مقصدهای واقعی profile لینک شدند.
- [x] لیست فاکتورهای ثبت‌شده صفحه‌بندی‌شده و سبز شد؛ مرجوعی‌ها و تراکنش‌های مالی از نمای کاربر hide شدند.
- [x] خطای ویرایش پروفایل به پیام فارسی قابل فهم map شد.
- [x] `ServiceDiscoveryExtension` مارکت endpointهای loopback را رد می‌کند و نام canonical مثل `customer-service` را مقدم می‌داند.
- [x] تغییر متناظر `ServiceDiscoveryExtension` در `corevia-kit` آماده شد.
- [x] نسخه سرویس‌های backend درگیر shared extension برای publish دوباره bump شد.

## باقی‌مانده
- [ ] MR کیت برای `Corevia.Kit.ServiceDiscovery.Core 1.0.1` merge و publish شود.
- [ ] MR backend با version bump سرویس‌های درگیر shared extension merge شود تا build/deploy کامل سرویس‌ها به tag تکراری نخورد.
- [ ] MR frontend فقط اگر لینک/مستند جداگانه UI مانده باشد، با حذف roadmap جدا و ارجاع به همین roadmap merge شود.
- [ ] بعد از deploy، smoke شارژ کیف پول انجام شود: رسید مستقل، پیامک template `206405`، refresh مانده حساب و نمایش UI بررسی شود.
- [ ] بعد از deploy، smoke خرید آنلاین انجام شود: پیش‌فاکتور، رسید، فاکتور، پیامک template `180507`، لینک‌های نتیجه و refresh لیست‌ها بررسی شود.
- [ ] اگر discovery هنوز fallback ثابت نشان داد، registration عملیاتی CustomerService در Consul به endpoint قابل دسترس بین کانتینری اصلاح شود.

## لینک‌های مرجع
- Spec rule پرداخت: [market-payment-profile-payment-rule.fa.md](../specs/market-payment-profile-payment-rule.fa.md)
- Spec runtime/reconciliation: [market-payment-profile-runtime-reconciliation.fa.md](../specs/market-payment-profile-runtime-reconciliation.fa.md)
- Spec UI checkout/result/profile: `corevia-nikplus-ui/docs/specs/checkout-flow/contracts.fa.md`
- Roadmap ارتباطات ماژول‌فرست: [market-module-first-communication-roadmap.fa.md](./services/market-module-first-communication-roadmap.fa.md)
- Roadmap مادر پلتفرم پرداخت (هماهنگی با مهاجرت ریپوی PaymentService و پرووایدر IranTarakonesh): [payment-platform-roadmap.fa.md](./payment-platform-roadmap.fa.md)

## Run / Usage
- برای ادامه کار، همین roadmap و specهای لینک‌شده بالا را source of truth بگیرید.
- بعد از هر merge/deploy، smoke شارژ کیف پول و خرید آنلاین را طبق Definition of Done اجرا کنید.

## Validation / Verification
- `scripts/docs/enforce-change-policy.sh --ci origin/develop`
- smoke زنده شارژ کیف پول: receipt مستقل، SMS `206405`، refresh مانده و UI.
- smoke زنده خرید آنلاین: proforma، receipt، invoice، SMS `180507`، لینک‌ها و refresh لیست‌ها.

## Troubleshooting
- اگر receipt/invoice ساخته شد ولی SMS خطا داد، پرداخت موفق نباید fail شود؛ وضعیت notification و retry را بررسی کنید.
- اگر مانده حساب صفر یا ناسازگار است، ترتیب خواندن `AccountingRemainder -> RemainderWithoutCheque -> CreditRemainder -> 0` را در backend و UI چک کنید.
- اگر discovery به fallback ثابت رفت، registration سرویس در Consul را بررسی کنید و مقدار ثابت را source اصلی نکنید.

## Change Log
- 2026-07-02: رودمپ‌های جداگانه backend/frontend پرداخت به این رودمپ واحد منتقل شد؛ لاگ تست و دیباگ از roadmap حذف شد و Definition of Done یکپارچه شد.
- 1405/06/23: Parent این رودمپ از entrypoint ریشهٔ مارکت به [رودمپ مادر پلتفرم پرداخت](./payment-platform-roadmap.fa.md) تغییر کرد، بعد از جدا شدن رودمپ ریپو/زیرساخت/پرووایدر PaymentService (`payment-service-repo-migration-roadmap`) به‌عنوان یک رودمپ مستقل sibling.

## Ownership
Product Engineering, Backend Engineering, Frontend Engineering
